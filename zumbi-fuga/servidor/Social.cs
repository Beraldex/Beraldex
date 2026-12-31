using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using FugaLotada.Core;

namespace FugaLotada.Server
{
    /// <summary>
    /// A parte social do refúgio: visitas, presentes, troféus e resgates em dupla.
    /// Permissão, limite e prêmio são sempre decididos aqui, na hora de cada pedido.
    /// </summary>
    public sealed partial class Service
    {
        public const int GiftFood = 1, GiftsPerDay = 3, RescueDays = 14, MaxRescues = 5, RescueLevel = 11;

        const string SocialTables = @"
CREATE TABLE IF NOT EXISTS cities(player INTEGER PRIMARY KEY REFERENCES players ON DELETE CASCADE, look TEXT NOT NULL);
CREATE TABLE IF NOT EXISTS gifts(sender INTEGER NOT NULL REFERENCES players ON DELETE CASCADE, target INTEGER NOT NULL REFERENCES players ON DELETE CASCADE,
  day INTEGER NOT NULL, food INTEGER NOT NULL, taken INTEGER NOT NULL DEFAULT 0, PRIMARY KEY(sender, target, day));
CREATE TABLE IF NOT EXISTS closed(week INTEGER PRIMARY KEY);
CREATE TABLE IF NOT EXISTS trophies(player INTEGER NOT NULL REFERENCES players ON DELETE CASCADE, week INTEGER NOT NULL, category TEXT NOT NULL, place INTEGER NOT NULL, PRIMARY KEY(player, week, category));
CREATE TABLE IF NOT EXISTS prizes(player INTEGER NOT NULL REFERENCES players ON DELETE CASCADE, prize TEXT NOT NULL, at INTEGER NOT NULL, PRIMARY KEY(player, prize));
CREATE TABLE IF NOT EXISTS rescues(code TEXT PRIMARY KEY, a INTEGER REFERENCES players ON DELETE SET NULL, b INTEGER REFERENCES players ON DELETE SET NULL,
  own0 INTEGER REFERENCES players ON DELETE SET NULL, own1 INTEGER REFERENCES players ON DELETE SET NULL, accepted INTEGER NOT NULL,
  number INTEGER NOT NULL, seed0 INTEGER NOT NULL, seed1 INTEGER NOT NULL, created INTEGER NOT NULL, expires INTEGER NOT NULL);
CREATE TABLE IF NOT EXISTS rescue_parts(code TEXT NOT NULL REFERENCES rescues ON DELETE CASCADE, side INTEGER NOT NULL, player INTEGER REFERENCES players ON DELETE SET NULL,
  saved INTEGER NOT NULL, moves TEXT NOT NULL, at INTEGER NOT NULL, PRIMARY KEY(code, side));";

        Player Other(Player me, string handle)
        {
            var other = List("SELECT " + PlayerFields + " FROM players WHERE handle=$1", ReadPlayer, handle).FirstOrDefault();
            // Quem não é amigo recebe a mesma resposta de quem não existe.
            return other == null || other.Id == me.Id || !AreFriends(me.Id, other.Id) || Blocked(me.Id, other.Id) ? throw new Refused(404, "unknown") : other;
        }

        // ---------------------------------------------------------------- visitas

        /// <summary>Liga e atualiza, ou desliga e apaga, a aparência que os amigos podem ver.</summary>
        public void City(Player me, bool open, string look) => Do(() =>
        {
            if (!open) return Run("DELETE FROM cities WHERE player=$1", me.Id);
            var city = CityLook.Parse(look) ?? throw new Refused(400, "city");
            return Run("INSERT INTO cities VALUES($1,$2) ON CONFLICT(player) DO UPDATE SET look=excluded.look", me.Id, city.Encode());
        });

        bool Open(Player p) => p.Visibility != "none" && Number("SELECT count(*) FROM cities WHERE player=$1", p.Id) > 0;

        /// <summary>Amizade, bloqueio e permissão são conferidos a cada visita.</summary>
        public (Player who, string look, List<Trophy> trophies) Visit(Player me, string handle) => Do(() =>
        {
            CloseWeeks();
            var other = Other(me, handle);
            if (!Open(other)) throw new Refused(403, "private");
            return (other, Word("SELECT look FROM cities WHERE player=$1", other.Id), TrophiesOf(other.Id));
        });

        // ---------------------------------------------------------------- troféus

        public sealed class Trophy { public int Week, Place; }

        List<Trophy> TrophiesOf(long id) => List("SELECT week,place FROM trophies WHERE player=$1 ORDER BY place, week DESC LIMIT 60", r => new Trophy { Week = r.GetInt32(0), Place = r.GetInt32(1) }, id);

        /// <summary>
        /// Entrega os troféus das semanas que terminaram, uma vez cada. Vale o placar que todos veem;
        /// empate divide a posição, como no ranking, e quem não aparece para todos não concorre.
        /// </summary>
        void CloseWeeks()
        {
            foreach (int week in List("SELECT DISTINCT week FROM weekly WHERE week<$1 AND week NOT IN (SELECT week FROM closed)", r => r.GetInt32(0), Week))
            {
                Run(@"INSERT OR IGNORE INTO trophies SELECT player,$1,'global',place FROM (SELECT player, RANK() OVER (ORDER BY s DESC) AS place FROM
                    (SELECT w.player, sum(w.score) AS s FROM weekly w JOIN players p ON p.id=w.player WHERE w.week=$1 AND p.visibility='all' GROUP BY w.player)) WHERE place<=3", week);
                Run("INSERT INTO closed VALUES($1)", week);
            }
        }

        // ---------------------------------------------------------------- presentes

        int Day => (int)(Time / 86400);

        /// <summary>Um alimento por amigo por dia, até três amigos. Repetir o pedido não envia outro. Chamar dentro de Once.</summary>
        public int Gift(Player me, string handle)
        {
            var other = Other(me, handle);
            if (Number("SELECT count(*) FROM gifts WHERE sender=$1 AND target=$2 AND day=$3", me.Id, other.Id, Day) > 0) throw new Refused(409, "gifted");
            if (Left(me) <= 0) throw new Refused(429, "gifts");
            Run("INSERT INTO gifts(sender,target,day,food) VALUES($1,$2,$3,$4)", me.Id, other.Id, Day, GiftFood);
            return Left(me);
        }

        int Left(Player me) => GiftsPerDay - (int)Number("SELECT count(*) FROM gifts WHERE sender=$1 AND day=$2", me.Id, Day);

        const string Waiting = " FROM gifts WHERE target=$1 AND taken=0 AND sender NOT IN (SELECT b FROM blocks WHERE a=$1 UNION SELECT a FROM blocks WHERE b=$1)";

        /// <summary>Recebe tudo o que está esperando. Chamar dentro de Once: a mesma chave devolve a mesma resposta.</summary>
        public (int food, List<string> from) Collect(Player me)
        {
            int food = (int)Number("SELECT COALESCE(sum(food),0)" + Waiting, me.Id);
            var from = List("SELECT nick FROM players WHERE id IN (SELECT sender" + Waiting + ") ORDER BY nick", r => r.GetString(0), me.Id);
            Run("UPDATE gifts SET taken=1 WHERE rowid IN (SELECT rowid" + Waiting + ")", me.Id);
            Run("DELETE FROM gifts WHERE taken=1 AND day<$1", Day - 40);
            return (food, from);
        }

        // ---------------------------------------------------------------- resgate em dupla

        public sealed class Side { public Board Board; public int People, Saved; public bool Done, Mine; public Player Who; }
        public sealed class Rescue
        {
            public string Code, Status;
            public long A, B, Own0, Own1, Expires;
            public bool Accepted, Mine;
            public int Number, Seed0, Seed1;
            public Side[] Sides;
            public Player With;
            public int Goal => Sides[0].People + Sides[1].People;
            public int Saved => Sides[0].Saved + Sides[1].Saved;
        }

        const string RescueFields = "code,COALESCE(a,0),COALESCE(b,0),COALESCE(own0,0),COALESCE(own1,0),accepted,number,seed0,seed1,expires";
        Rescue ReadRescue(Microsoft.Data.Sqlite.SqliteDataReader r) => new Rescue
        {
            Code = r.GetString(0), A = r.GetInt64(1), B = r.GetInt64(2), Own0 = r.GetInt64(3), Own1 = r.GetInt64(4), Accepted = r.GetInt32(5) == 1,
            Number = r.GetInt32(6), Seed0 = r.GetInt32(7), Seed1 = r.GetInt32(8), Expires = r.GetInt64(9)
        };

        Rescue Fill(Player me, Rescue r)
        {
            var parts = List("SELECT side,COALESCE(player,0),saved FROM rescue_parts WHERE code=$1", x => (side: x.GetInt32(0), player: x.GetInt64(1), saved: x.GetInt32(2)), r.Code);
            // Só aparece o nome de quem ainda está na missão.
            Player Name(long id) => id > 0 && (id == r.A || id == r.B) && !Blocked(me.Id, id) ? Load(id) : null;
            r.Sides = new Side[2];
            for (int i = 0; i < 2; i++)
            {
                var board = new Board(r.Number, i == 0 ? r.Seed0 : r.Seed1);
                long own = i == 0 ? r.Own0 : r.Own1;
                bool done = parts.Any(p => p.side == i);
                long by = done ? parts.First(p => p.side == i).player : own;
                // A parte de quem saiu fica livre para quem continuou.
                r.Sides[i] = new Side { Board = board, People = Build(board).Queue.Length, Done = done, Saved = done ? parts.First(p => p.side == i).saved : 0, Mine = by == me.Id || !done && own == 0, Who = Name(by) };
            }
            r.Mine = r.A == me.Id;
            r.With = Name(me.Id == r.A ? r.B : r.A);
            r.Status = parts.Count == 2 ? "done" : r.Expires <= Time ? "expired" : !r.Accepted && r.B == me.Id ? "invited" : "open";
            return r;
        }

        Rescue FindRescue(Player me, string code) =>
            List("SELECT " + RescueFields + " FROM rescues WHERE code=$1 AND (a=$2 OR b=$2)", ReadRescue, code, me.Id).FirstOrDefault() ?? throw new Refused(404, "unknown");

        List<Rescue> RescuesOf(Player me) =>
            List("SELECT " + RescueFields + " FROM rescues WHERE (a=$1 OR b=$1) AND expires>$2 ORDER BY created DESC LIMIT 20", ReadRescue, me.Id, Time - 7 * 86400).Select(r => Fill(me, r)).ToList();

        /// <summary>Começa com um amigo ou, sem ninguém, sozinho nos dois tabuleiros. Chamar dentro de Once.</summary>
        public Rescue StartRescue(Player me, string handle)
        {
            var friend = string.IsNullOrEmpty(handle) ? null : Other(me, handle);
            if (friend != null && friend.Invites == "none") throw new Refused(403, "closed");
            var open = RescuesOf(me).Where(r => r.Status == "open" || r.Status == "invited").ToList();
            // Já existe uma com a mesma pessoa: é a mesma.
            var same = open.FirstOrDefault(r => friend != null ? r.A == friend.Id || r.B == friend.Id : r.B == 0 && r.A == me.Id);
            if (same != null) return same;
            if (open.Count >= MaxRescues) throw new Refused(429, "limit");
            string code;
            do code = Letters(CodeLength); while (Number("SELECT count(*) FROM rescues WHERE code=$1", code) > 0);
            int seed = 60000000 + RandomNumberGenerator.GetInt32(9000000);
            Run("INSERT INTO rescues VALUES($1,$2,$3,$2,$4,$5,$6,$7,$8,$9,$10)", code, me.Id, friend?.Id, friend?.Id ?? me.Id, friend == null ? 1 : 0,
                RescueLevel, seed, seed + 9500000, Time, Time + RescueDays * 86400L);
            return Fill(me, FindRescue(me, code));
        }

        public Rescue ActRescue(Player me, string code, string action) => Do(() =>
        {
            var r = FindRescue(me, code);
            if (action == "accept") { if (r.B == me.Id) Run("UPDATE rescues SET accepted=1 WHERE code=$1", code); }
            else if (action == "leave") { Quit(me.Id, r); return null; }
            else throw new Refused(404, "unknown");
            return Fill(me, FindRescue(me, code));
        });

        /// <summary>Quem sai deixa a sua parte para o outro; o que já foi feito continua contando.</summary>
        void Quit(long id, Rescue r)
        {
            foreach (string c in new[] { "a", "b", "own0", "own1" }) Run("UPDATE rescues SET " + c + "=NULL WHERE code=$1 AND " + c + "=$2", r.Code, id);
            // Convite que ninguém aceitou some com quem o mandou.
            Run("DELETE FROM rescues WHERE code=$1 AND a IS NULL AND (b IS NULL OR accepted=0)", r.Code);
        }

        /// <summary>Ao desfazer a amizade, quem pediu sai dos resgates que os dois tinham em aberto.</summary>
        void PartWays(long me, long other)
        {
            foreach (var r in List("SELECT " + RescueFields + " FROM rescues WHERE (a=$1 AND b=$2) OR (a=$2 AND b=$1)", ReadRescue, me, other)) Quit(me, r);
        }

        /// <summary>Uma parte cumprida, refeita com as regras do servidor. Cada parte conta uma vez. Chamar dentro de Once.</summary>
        public Rescue PlayRescue(Player me, string code, int side, Run run)
        {
            var r = Fill(me, FindRescue(me, code));
            if (side < 0 || side > 1) throw new Refused(404, "board");
            if (r.Sides[side].Done) return r;
            if (r.Status == "expired") throw new Refused(410, "expired");
            if (r.Status == "invited" || !r.Sides[side].Mine) throw new Refused(403, "closed");
            Judge(Build(r.Sides[side].Board), run);
            Run("INSERT INTO rescue_parts VALUES($1,$2,$3,$4,$5,$6)", code, side, me.Id, r.Sides[side].People, run.Moves, Time);
            r = Fill(me, FindRescue(me, code));
            if (r.Status == "done") Run("INSERT OR IGNORE INTO prizes SELECT DISTINCT player,'rescue',$2 FROM rescue_parts WHERE code=$1 AND player IS NOT NULL", code, Time);
            return r;
        }

        // ---------------------------------------------------------------- resumo

        public sealed class Summary
        {
            public bool Open;
            public int Gifts, Left, Duels;
            public List<string> Gifted, Prizes, Visitable;
            public List<Trophy> Trophies;
            public List<Rescue> Rescues;
        }

        /// <summary>Tudo o que a tela de amigos e o refúgio precisam saber, num pedido só.</summary>
        public Summary Social(Player me) => Do(() =>
        {
            CloseWeeks();
            return new Summary
            {
                Open = Open(me), Gifts = (int)Number("SELECT COALESCE(sum(food),0)" + Waiting, me.Id), Left = Left(me),
                Gifted = List("SELECT handle FROM players WHERE id IN (SELECT target FROM gifts WHERE sender=$1 AND day=$2)", r => r.GetString(0), me.Id, Day),
                Visitable = List("SELECT p.handle FROM players p JOIN cities c ON c.player=p.id WHERE p.visibility<>'none' AND p.id IN (SELECT b FROM friends WHERE a=$1)", r => r.GetString(0), me.Id),
                Prizes = List("SELECT prize FROM prizes WHERE player=$1", r => r.GetString(0), me.Id),
                Trophies = TrophiesOf(me.Id), Rescues = RescuesOf(me),
                Duels = (int)Number("SELECT count(*) FROM challenges c WHERE c.target=$1 AND c.revoked=0 AND c.expires>$2 AND c.rules=$3 AND c.player NOT IN (SELECT b FROM blocks WHERE a=$1 UNION SELECT a FROM blocks WHERE b=$1) AND NOT EXISTS(SELECT 1 FROM results r WHERE r.code=c.code AND r.player=$1)", me.Id, Time, Boards.Rules)
            };
        });
    }
}
