using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using FugaLotada.Core;
using Microsoft.Data.Sqlite;

namespace FugaLotada.Server
{
    /// <summary>Recusa com motivo conhecido pelo jogo.</summary>
    public sealed class Refused : Exception
    {
        public readonly int Status;
        public Refused(int status, string reason) : base(reason) { Status = status; }
    }

    public sealed class Player
    {
        public long Id;
        /// <summary>Referência pública e aleatória. O Id nunca sai do servidor.</summary>
        public string Handle, Nick, Visibility, Invites;
        public int Avatar, Frame;
    }

    public sealed class Run { public int Number = -1, Seed = -1, Rules; public string Print, Moves; }

    /// <summary>
    /// Identidade, ranking, amizades e desafios. Quem decide pontos, prazos e semanas é sempre este lado:
    /// o jogo manda só os toques. Uma operação por vez, cada uma em uma transação.
    /// </summary>
    public sealed partial class Service : IDisposable
    {
        public const int InviteDays = 7, ChallengeDays = 14, MaxFriends = 200, MaxOpenInvites = 20, InviteUses = 10, PageSize = 25, Top = 100;
        const string CodeLetters = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
        const int CodeLength = 10;

        readonly SqliteConnection db;
        readonly object gate = new object();
        public Func<DateTime> Now = () => DateTime.UtcNow;

        public Service(string path)
        {
            db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, ForeignKeys = true }.ToString());
            db.Open();
            Run("PRAGMA journal_mode=WAL; PRAGMA synchronous=NORMAL; PRAGMA secure_delete=ON;");
            Run(@"
CREATE TABLE IF NOT EXISTS players(id INTEGER PRIMARY KEY AUTOINCREMENT, handle TEXT UNIQUE NOT NULL, install TEXT UNIQUE, token TEXT UNIQUE NOT NULL,
  recovery TEXT UNIQUE, nick TEXT UNIQUE NOT NULL, avatar INTEGER NOT NULL, frame INTEGER NOT NULL DEFAULT 0,
  visibility TEXT NOT NULL DEFAULT 'all', invites TEXT NOT NULL DEFAULT 'friends', created INTEGER NOT NULL);
CREATE TABLE IF NOT EXISTS weekly(player INTEGER NOT NULL REFERENCES players ON DELETE CASCADE, week INTEGER NOT NULL, board INTEGER NOT NULL,
  score INTEGER NOT NULL, stars INTEGER NOT NULL, combo INTEGER NOT NULL, quiet INTEGER NOT NULL, moves TEXT NOT NULL, at INTEGER NOT NULL, PRIMARY KEY(player, week, board));
CREATE INDEX IF NOT EXISTS weekly_week ON weekly(week);
CREATE TABLE IF NOT EXISTS campaign(player INTEGER NOT NULL REFERENCES players ON DELETE CASCADE, level INTEGER NOT NULL, stars INTEGER NOT NULL,
  moves TEXT NOT NULL, at INTEGER NOT NULL, PRIMARY KEY(player, level));
CREATE TABLE IF NOT EXISTS friends(a INTEGER NOT NULL REFERENCES players ON DELETE CASCADE, b INTEGER NOT NULL REFERENCES players ON DELETE CASCADE, at INTEGER NOT NULL, PRIMARY KEY(a, b));
CREATE TABLE IF NOT EXISTS blocks(a INTEGER NOT NULL REFERENCES players ON DELETE CASCADE, b INTEGER NOT NULL REFERENCES players ON DELETE CASCADE, PRIMARY KEY(a, b));
CREATE TABLE IF NOT EXISTS reports(by_player INTEGER NOT NULL REFERENCES players ON DELETE CASCADE, target INTEGER NOT NULL REFERENCES players ON DELETE CASCADE, nick TEXT NOT NULL, at INTEGER NOT NULL, PRIMARY KEY(by_player, target, nick));
CREATE TABLE IF NOT EXISTS invites(code TEXT PRIMARY KEY, player INTEGER NOT NULL REFERENCES players ON DELETE CASCADE, expires INTEGER NOT NULL, revoked INTEGER NOT NULL DEFAULT 0);
CREATE TABLE IF NOT EXISTS invite_answers(code TEXT NOT NULL REFERENCES invites ON DELETE CASCADE, player INTEGER NOT NULL REFERENCES players ON DELETE CASCADE, accepted INTEGER NOT NULL, at INTEGER NOT NULL, PRIMARY KEY(code, player));
CREATE TABLE IF NOT EXISTS challenges(code TEXT PRIMARY KEY, player INTEGER NOT NULL REFERENCES players ON DELETE CASCADE, target INTEGER REFERENCES players ON DELETE CASCADE,
  parent TEXT, number INTEGER NOT NULL, seed INTEGER NOT NULL, rules INTEGER NOT NULL, print TEXT NOT NULL, created INTEGER NOT NULL, expires INTEGER NOT NULL, revoked INTEGER NOT NULL DEFAULT 0);
CREATE TABLE IF NOT EXISTS results(code TEXT NOT NULL REFERENCES challenges ON DELETE CASCADE, player INTEGER NOT NULL REFERENCES players ON DELETE CASCADE,
  score INTEGER NOT NULL, stars INTEGER NOT NULL, combo INTEGER NOT NULL, quiet INTEGER NOT NULL, tries INTEGER NOT NULL, moves TEXT NOT NULL, at INTEGER NOT NULL, PRIMARY KEY(code, player));
CREATE TABLE IF NOT EXISTS saves(player INTEGER PRIMARY KEY REFERENCES players ON DELETE CASCADE, rev INTEGER NOT NULL, data TEXT NOT NULL, at INTEGER NOT NULL);
CREATE TABLE IF NOT EXISTS done(player INTEGER NOT NULL REFERENCES players ON DELETE CASCADE, key TEXT NOT NULL, answer TEXT NOT NULL, at INTEGER NOT NULL, PRIMARY KEY(player, key));" + SocialTables);
        }

        public void Dispose() => db.Dispose();

        // ---------------------------------------------------------------- banco

        SqliteTransaction current;

        SqliteCommand Command(string sql, object[] args)
        {
            var c = db.CreateCommand();
            c.CommandText = sql;
            c.Transaction = current;
            for (int i = 0; i < args.Length; i++) c.Parameters.AddWithValue("$" + (i + 1), args[i] ?? DBNull.Value);
            return c;
        }

        int Run(string sql, params object[] args) { using var c = Command(sql, args); return c.ExecuteNonQuery(); }

        List<T> List<T>(string sql, Func<SqliteDataReader, T> read, params object[] args)
        {
            using var c = Command(sql, args);
            using var r = c.ExecuteReader();
            var list = new List<T>();
            while (r.Read()) list.Add(read(r));
            return list;
        }

        long Number(string sql, params object[] args) { using var c = Command(sql, args); return c.ExecuteScalar() is long n ? n : 0; }
        string Word(string sql, params object[] args) { using var c = Command(sql, args); return c.ExecuteScalar() as string; }

        /// <summary>Tudo ou nada: se algo for recusado no meio, o banco volta ao que era.</summary>
        T Do<T>(Func<T> work)
        {
            lock (gate)
            {
                using var t = db.BeginTransaction();
                current = t;
                try
                {
                    var result = work();
                    t.Commit();
                    return result;
                }
                finally { current = null; }
            }
        }

        /// <summary>O mesmo pedido repetido, com a mesma chave, devolve a mesma resposta sem agir de novo.</summary>
        public string Once(Player p, string key, Func<string> work)
        {
            if (string.IsNullOrEmpty(key) || key.Length > 64) throw new Refused(400, "key");
            return Do(() =>
            {
                var before = Word("SELECT answer FROM done WHERE player=$1 AND key=$2", p.Id, key);
                if (before != null) return before;
                var answer = work();
                Run("INSERT INTO done VALUES($1,$2,$3,$4)", p.Id, key, answer, Time);
                Run("DELETE FROM done WHERE at<$1", Time - 40L * 86400);
                return answer;
            });
        }

        long Time => new DateTimeOffset(DateTime.SpecifyKind(Now(), DateTimeKind.Utc)).ToUnixTimeSeconds();
        public long UnixNow => Time;
        public int Week => Boards.WeekOf(Now());
        static long Unix(DateTime utc) => new DateTimeOffset(utc).ToUnixTimeSeconds();
        public static long WeekEnds(int week) => Unix(Boards.WeekStart(week + 1));

        static string Hash(string secret) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));
        static string Secret() => Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        static string Letters(int n) => new string(Enumerable.Range(0, n).Select(_ => CodeLetters[RandomNumberGenerator.GetInt32(CodeLetters.Length)]).ToArray());

        // ---------------------------------------------------------------- identidade

        // Só combinações deste catálogo: ninguém digita apelido, então não há o que ofender.
        static readonly string[] First = { "Rusty", "Lucky", "Quiet", "Brave", "Dusty", "Swift", "Foggy", "Midnight", "Turbo", "Sleepy", "Sunny", "Stormy", "Silver", "Copper", "Wild", "Lone", "Neon", "Frosty", "Smoky", "Golden" };
        static readonly string[] Second = { "Raven", "Driver", "Fox", "Wolf", "Mechanic", "Scout", "Rider", "Badger", "Ranger", "Pilot", "Lynx", "Falcon", "Nomad", "Otter", "Medic", "Coyote", "Turtle", "Panda", "Bison", "Comet" };
        public const int Avatars = 8;

        string NewNick()
        {
            for (int digits = 100; ; digits *= 10)
                for (int i = 0; i < 20; i++)
                {
                    string nick = First[RandomNumberGenerator.GetInt32(First.Length)] + Second[RandomNumberGenerator.GetInt32(Second.Length)] + RandomNumberGenerator.GetInt32(10, digits);
                    if (Number("SELECT count(*) FROM players WHERE nick=$1", nick) == 0) return nick;
                }
        }

        const string PlayerFields = "id,handle,nick,avatar,frame,visibility,invites";
        static Player ReadPlayer(SqliteDataReader r) => new Player { Id = r.GetInt64(0), Handle = r.GetString(1), Nick = r.GetString(2), Avatar = r.GetInt32(3), Frame = r.GetInt32(4), Visibility = r.GetString(5), Invites = r.GetString(6) };

        public (string token, Player player) Guest(string install) => Do(() =>
        {
            if (string.IsNullOrEmpty(install) || install.Length < 20 || install.Length > 64) throw new Refused(400, "key");
            string token = Secret(), key = Hash(install);
            // A chave de instalação é secreta e aleatória; repetir o pedido troca a credencial do mesmo perfil.
            if (Run("UPDATE players SET token=$1 WHERE install=$2", Hash(token), key) == 0)
                Run("INSERT INTO players(handle,install,token,nick,avatar,created) VALUES($1,$2,$3,$4,$5,$6)", Letters(12), key, Hash(token), NewNick(), RandomNumberGenerator.GetInt32(Avatars), Time);
            return (token, List("SELECT " + PlayerFields + " FROM players WHERE install=$1", ReadPlayer, key)[0]);
        });

        public Player Who(string token)
        {
            if (string.IsNullOrEmpty(token)) throw new Refused(401, "auth");
            return Do(() => List("SELECT " + PlayerFields + " FROM players WHERE token=$1", ReadPlayer, Hash(token)).FirstOrDefault()) ?? throw new Refused(401, "auth");
        }

        /// <summary>Código para recuperar o perfil em outro aparelho. Só o resumo dele fica guardado; um novo cancela o anterior.</summary>
        public string RecoveryCode(Player p) => Do(() =>
        {
            string code = Letters(20);
            Run("UPDATE players SET recovery=$1 WHERE id=$2", Hash(code), p.Id);
            return code;
        });

        /// <summary>O aparelho antigo perde o acesso: cada perfil fica em um aparelho por vez.</summary>
        public (string token, Player player) Recover(string code) => Do(() =>
        {
            string token = Secret(), key = Hash(code ?? "");
            var p = List("SELECT " + PlayerFields + " FROM players WHERE recovery=$1", ReadPlayer, key).FirstOrDefault() ?? throw new Refused(404, "unknown");
            Run("UPDATE players SET token=$1, install=NULL WHERE id=$2", Hash(token), p.Id);
            return (token, p);
        });

        public Player Change(Player p, int? avatar, string visibility, string invites, bool newNick) => Do(() =>
        {
            if (avatar is int a) { if (a < 0 || a >= Avatars) throw new Refused(400, "avatar"); Run("UPDATE players SET avatar=$1 WHERE id=$2", a, p.Id); }
            if (visibility != null) { if (!Levels.Contains(visibility)) throw new Refused(400, "visibility"); Run("UPDATE players SET visibility=$1 WHERE id=$2", visibility, p.Id); }
            if (invites != null) { if (!Levels.Contains(invites)) throw new Refused(400, "invites"); Run("UPDATE players SET invites=$1 WHERE id=$2", invites, p.Id); }
            if (newNick) Run("UPDATE players SET nick=$1 WHERE id=$2", NewNick(), p.Id);
            return Load(p.Id);
        });

        static readonly string[] Levels = { "all", "friends", "none" };
        Player Load(long id) => List("SELECT " + PlayerFields + " FROM players WHERE id=$1", ReadPlayer, id).FirstOrDefault();

        public void Delete(Player p) => Do(() => Run("DELETE FROM players WHERE id=$1", p.Id));

        // ---------------------------------------------------------------- conferência das partidas

        /// <summary>Refaz a partida com as regras do servidor. O total que o jogo mostrou não importa.</summary>
        static Score Judge(Board board, Run run, string print = null)
        {
            if (run.Rules != Boards.Rules) throw new Refused(409, "version");
            if (print != null && run.Print != print) throw new Refused(409, "board");
            var level = Build(board);
            // Uma fase que mudou numa atualização continua valendo como era quando a partida foi jogada.
            if (run.Print != Boards.Print(level)) level = board.Build(run.Print) ?? throw new Refused(409, "board");
            var game = Boards.Replay(level, run.Moves) ?? throw new Refused(422, "invalid");
            return Boards.ScoreOf(game);
        }

        static readonly Dictionary<(int, int), Level> cache = new Dictionary<(int, int), Level>();
        static Level Build(Board b)
        {
            lock (cache)
            {
                if (cache.Count > 500) cache.Clear();
                return cache.TryGetValue((b.Number, b.Seed), out var level) ? level : cache[(b.Number, b.Seed)] = b.Build();
            }
        }
        public static string PrintOf(Board b) => Boards.Print(Build(b));

        public sealed class Entry { public int Board, Total, Stars, Combo, Quiet; }

        /// <summary>Guarda só a melhor partida de cada tabuleiro. Fora da semana atual, não entra em lugar nenhum.</summary>
        public (Score score, int best, int total, bool improved) Weekly(Player p, int week, int board, Run run)
        {
            if (week != Week) throw new Refused(410, "week");
            if (board < 0 || board >= Boards.WeeklyLevels.Length) throw new Refused(404, "board");
            var score = Judge(Boards.Weekly(week, board), run);
            int before = (int)Number("SELECT score FROM weekly WHERE player=$1 AND week=$2 AND board=$3", p.Id, week, board);
            if (score.Total > before)
                Run("INSERT INTO weekly VALUES($1,$2,$3,$4,$5,$6,$7,$8,$9) ON CONFLICT(player,week,board) DO UPDATE SET score=excluded.score, stars=excluded.stars, combo=excluded.combo, quiet=excluded.quiet, moves=excluded.moves, at=excluded.at",
                    p.Id, week, board, score.Total, score.Stars, score.Combo, score.Quiet, run.Moves, Time);
            // Molduras: só enfeite. 1 = jogou os cinco tabuleiros; 2 = três estrelas nos cinco.
            long all = Number("SELECT count(*) FROM weekly WHERE player=$1 AND week=$2", p.Id, week), stars = Number("SELECT COALESCE(sum(stars),0) FROM weekly WHERE player=$1 AND week=$2", p.Id, week);
            if (all == 5) Run("UPDATE players SET frame=max(frame,$1) WHERE id=$2", stars == 15 ? 2 : 1, p.Id);
            return (score, Math.Max(before, score.Total), (int)Number("SELECT sum(score) FROM weekly WHERE player=$1 AND week=$2", p.Id, week), score.Total > before);
        }

        public List<Entry> MyWeek(Player p, int week) => Do(() => List("SELECT board,score,stars,combo,quiet FROM weekly WHERE player=$1 AND week=$2 ORDER BY board",
            r => new Entry { Board = r.GetInt32(0), Total = r.GetInt32(1), Stars = r.GetInt32(2), Combo = r.GetInt32(3), Quiet = r.GetInt32(4) }, p.Id, week));

        /// <summary>Estrelas aceitas na fase, ou 0 se a partida não confere. Repetir só acrescenta a melhoria.</summary>
        public int Campaign(Player p, int level, Run run)
        {
            if (level < 1 || level > LevelGenerator.LevelCount) return 0;
            Score score;
            try { score = Judge(new Board(level), run); }
            catch (Refused) { return 0; }
            Run("INSERT INTO campaign VALUES($1,$2,$3,$4,$5) ON CONFLICT(player,level) DO UPDATE SET stars=excluded.stars, moves=excluded.moves, at=excluded.at WHERE excluded.stars>campaign.stars", p.Id, level, score.Stars, run.Moves, Time);
            return score.Stars;
        }

        // ---------------------------------------------------------------- ranking

        public sealed class Place { public int Position, Score; public Player Who; public bool Me, Hidden; }

        public sealed class Board2
        {
            public List<Place> Rows, Near;
            public Place Me;
            public int Players, Pages, Next;
        }

        public Board2 Ranking(Player me, string scope, string period, int page) => Do(() =>
        {
            string scores = period == "all" ? "SELECT player, sum(stars) AS s FROM campaign GROUP BY player"
                : "SELECT player, sum(score) AS s FROM weekly WHERE week=" + (period == "last" ? Week - 1 : Week) + " GROUP BY player";
            // Todos veem quem escolheu aparecer para todos; amigos veem também quem aparece só para amigos.
            string who = scope == "friends"
                ? "(p.id=$1 OR (p.visibility<>'none' AND p.id IN (SELECT b FROM friends WHERE a=$1)))"
                : "(p.id=$1 OR p.visibility='all')";
            var hidden = new HashSet<long>(List("SELECT b FROM blocks WHERE a=$1 UNION SELECT a FROM blocks WHERE b=$1", r => r.GetInt64(0), me.Id));
            var all = List("SELECT p.id,p.handle,p.nick,p.avatar,p.frame,p.visibility,p.invites,s.s FROM (" + scores + ") s JOIN players p ON p.id=s.player WHERE " + who + " ORDER BY s.s DESC, p.id",
                r => new Place { Who = ReadPlayer(r), Score = r.GetInt32(7) }, me.Id);
            for (int i = 0; i < all.Count; i++)
            {
                // Empate divide a posição; a ordem dentro dele serve só para exibir.
                all[i].Position = i > 0 && all[i].Score == all[i - 1].Score ? all[i - 1].Position : i + 1;
                all[i].Me = all[i].Who.Id == me.Id;
                all[i].Hidden = hidden.Contains(all[i].Who.Id);
            }
            int at = all.FindIndex(p => p.Me), shown = Math.Min(all.Count, Top);
            var board = new Board2
            {
                Players = all.Count,
                Pages = Math.Max(1, (shown + PageSize - 1) / PageSize),
                Rows = all.Take(shown).Skip(Math.Max(0, page) * PageSize).Take(PageSize).ToList(),
                Me = at < 0 ? null : all[at],
                Near = at < 0 ? new List<Place>() : all.Skip(Math.Max(0, at - 2)).Take(5).ToList()
            };
            if (at >= 0)
            {
                var above = all.Take(at).LastOrDefault(p => p.Score > all[at].Score);
                board.Next = above == null ? 0 : above.Score - all[at].Score;
            }
            return board;
        });

        // ---------------------------------------------------------------- amizades

        bool AreFriends(long a, long b) => Number("SELECT count(*) FROM friends WHERE a=$1 AND b=$2", a, b) > 0;
        bool Blocked(long a, long b) => Number("SELECT count(*) FROM blocks WHERE (a=$1 AND b=$2) OR (a=$2 AND b=$1)", a, b) > 0;

        string NewCode()
        {
            string code;
            do code = Letters(CodeLength);
            while (Number("SELECT count(*) FROM invites WHERE code=$1", code) + Number("SELECT count(*) FROM challenges WHERE code=$1", code) > 0);
            return code;
        }

        public sealed class Invite { public string Code, Status; public long Expires; public int Accepted; }

        /// <summary>Chamar dentro de Once.</summary>
        public Invite NewInvite(Player p)
        {
            if (Number("SELECT count(*) FROM invites WHERE player=$1 AND revoked=0 AND expires>$2", p.Id, Time) >= MaxOpenInvites) throw new Refused(429, "limit");
            var i = new Invite { Code = NewCode(), Expires = Time + InviteDays * 86400L, Status = "open" };
            Run("INSERT INTO invites(code,player,expires) VALUES($1,$2,$3)", i.Code, p.Id, i.Expires);
            return i;
        }

        public void Revoke(Player p, string code) => Do(() =>
            Run("UPDATE invites SET revoked=1 WHERE code=$1 AND player=$2", code, p.Id) + Run("UPDATE challenges SET revoked=1 WHERE code=$1 AND player=$2", code, p.Id) > 0
                ? 0 : throw new Refused(404, "unknown"));

        /// <summary>De quem é o código e se ainda vale. Olhar não aceita nada; me pode ser null.</summary>
        public (string kind, Player from, string status, long expires) Preview(Player me, string code) => Do(() =>
        {
            foreach (var kind in new[] { "friend", "challenge" })
            {
                var row = List("SELECT player,expires,revoked FROM " + (kind == "friend" ? "invites" : "challenges") + " WHERE code=$1", r => (player: r.GetInt64(0), expires: r.GetInt64(1), revoked: r.GetInt32(2)), code);
                if (row.Count == 0) continue;
                var from = Load(row[0].player);
                // Para quem está bloqueado, o código parece não existir.
                if (me != null && Blocked(me.Id, from.Id)) break;
                string status = row[0].revoked == 1 ? "revoked" : row[0].expires <= Time ? "expired" : me != null && me.Id == from.Id ? "self"
                    : kind == "friend" && me != null && AreFriends(me.Id, from.Id) ? "friends"
                    : kind == "friend" && me != null && Number("SELECT count(*) FROM invite_answers WHERE code=$1 AND player=$2", code, me.Id) > 0 ? "answered"
                    : kind == "friend" && Number("SELECT count(*) FROM invite_answers WHERE code=$1 AND accepted=1", code) >= InviteUses ? "expired" : "open";
                return (kind, from, status, row[0].expires);
            }
            throw new Refused(404, "unknown");
        });

        public void Answer(Player me, string code, bool accept) => Do(() =>
        {
            var row = List("SELECT player,expires,revoked FROM invites WHERE code=$1", r => (player: r.GetInt64(0), expires: r.GetInt64(1), revoked: r.GetInt32(2)), code);
            if (row.Count == 0 || Blocked(me.Id, row[0].player)) throw new Refused(404, "unknown");
            long from = row[0].player;
            if (from == me.Id) throw new Refused(409, "self");
            var before = List("SELECT accepted FROM invite_answers WHERE code=$1 AND player=$2", r => r.GetInt32(0), code, me.Id);
            // Aceitar duas vezes dá no mesmo; depois de recusar ou desfazer a amizade, é preciso outro convite.
            if (before.Count > 0) return before[0] == (accept ? 1 : 0) && (!accept || AreFriends(me.Id, from)) ? 0 : throw new Refused(409, "answered");
            if (row[0].revoked == 1) throw new Refused(410, "revoked");
            if (row[0].expires <= Time || Number("SELECT count(*) FROM invite_answers WHERE code=$1 AND accepted=1", code) >= InviteUses) throw new Refused(410, "expired");
            if (accept)
            {
                foreach (long id in new[] { me.Id, from })
                    if (Number("SELECT count(*) FROM friends WHERE a=$1", id) >= MaxFriends) throw new Refused(409, "limit");
                Run("INSERT OR IGNORE INTO friends VALUES($1,$2,$3),($2,$1,$3)", me.Id, from, Time);
            }
            return Run("INSERT INTO invite_answers VALUES($1,$2,$3,$4)", code, me.Id, accept ? 1 : 0, Time);
        });

        public (List<Player> friends, List<Player> blocked, List<Invite> invites) Friends(Player p) => Do(() => (
            List("SELECT " + PlayerFields + " FROM players WHERE id IN (SELECT b FROM friends WHERE a=$1) ORDER BY nick", ReadPlayer, p.Id),
            List("SELECT " + PlayerFields + " FROM players WHERE id IN (SELECT b FROM blocks WHERE a=$1) ORDER BY nick", ReadPlayer, p.Id),
            List("SELECT code,expires,(SELECT count(*) FROM invite_answers x WHERE x.code=invites.code AND accepted=1) FROM invites WHERE player=$1 AND revoked=0 AND expires>$2 ORDER BY expires DESC",
                r => new Invite { Code = r.GetString(0), Expires = r.GetInt64(1), Accepted = r.GetInt32(2), Status = "open" }, p.Id, Time)));

        public void Act(Player me, string handle, string action) => Do(() =>
        {
            var other = List("SELECT " + PlayerFields + " FROM players WHERE handle=$1", ReadPlayer, handle).FirstOrDefault();
            if (other == null || other.Id == me.Id) throw new Refused(404, "unknown");
            switch (action)
            {
                case "remove":
                    PartWays(me.Id, other.Id);
                    return Run("DELETE FROM friends WHERE (a=$1 AND b=$2) OR (a=$2 AND b=$1)", me.Id, other.Id);
                case "block":
                    PartWays(me.Id, other.Id);
                    Run("DELETE FROM friends WHERE (a=$1 AND b=$2) OR (a=$2 AND b=$1)", me.Id, other.Id);
                    return Run("INSERT OR IGNORE INTO blocks VALUES($1,$2)", me.Id, other.Id);
                case "unblock": return Run("DELETE FROM blocks WHERE a=$1 AND b=$2", me.Id, other.Id);
                case "report": return Run("INSERT OR IGNORE INTO reports VALUES($1,$2,$3,$4)", me.Id, other.Id, other.Nick, Time);
                default: throw new Refused(404, "unknown");
            }
        });

        // ---------------------------------------------------------------- desafios

        public sealed class Result { public Player Who; public Entry Entry; public int Tries; }
        public sealed class Duel
        {
            public string Code, Parent, Print;
            public long Player, Target, Expires;
            public int Number, Seed, Rules;
            public bool Revoked;
            public List<Result> Results;
            public Player From, To;
        }

        const string DuelFields = "code,parent,player,target,number,seed,rules,print,expires,revoked";
        Duel ReadDuel(SqliteDataReader r) => new Duel
        {
            Code = r.GetString(0), Parent = r.IsDBNull(1) ? "" : r.GetString(1), Player = r.GetInt64(2), Target = r.IsDBNull(3) ? 0 : r.GetInt64(3),
            Number = r.GetInt32(4), Seed = r.GetInt32(5), Rules = r.GetInt32(6), Print = r.GetString(7), Expires = r.GetInt64(8), Revoked = r.GetInt32(9) == 1
        };

        /// <summary>Quem criou vê todos os resultados; os outros veem só o de quem criou e o próprio.</summary>
        Duel Fill(Player me, Duel d)
        {
            d.From = Load(d.Player);
            d.To = d.Target > 0 ? Load(d.Target) : null;
            d.Results = List("SELECT p.id,p.handle,p.nick,p.avatar,p.frame,p.visibility,p.invites,r.score,r.stars,r.combo,r.quiet,r.tries FROM results r JOIN players p ON p.id=r.player WHERE r.code=$1 ORDER BY r.score DESC, r.at",
                r => new Result { Who = ReadPlayer(r), Entry = new Entry { Total = r.GetInt32(7), Stars = r.GetInt32(8), Combo = r.GetInt32(9), Quiet = r.GetInt32(10) }, Tries = r.GetInt32(11) }, d.Code)
                .Where(r => me.Id == d.Player || r.Who.Id == me.Id || r.Who.Id == d.Player).ToList();
            return d;
        }

        Duel Find(Player me, string code)
        {
            var d = List("SELECT " + DuelFields + " FROM challenges WHERE code=$1", ReadDuel, code).FirstOrDefault();
            if (d == null || Blocked(me.Id, d.Player)) throw new Refused(404, "unknown");
            // Uma revanche ou um desafio direto é só entre os dois.
            if (d.Target > 0 && me.Id != d.Target && me.Id != d.Player) throw new Refused(404, "unknown");
            return d;
        }

        public Duel Challenge(Player me, string code) => Do(() => Fill(me, Find(me, code)));

        public List<Duel> Challenges(Player me) => Do(() =>
            List("SELECT " + DuelFields + " FROM challenges WHERE revoked=0 AND expires>$2 AND (player=$1 OR target=$1 OR code IN (SELECT code FROM results WHERE player=$1)) ORDER BY created DESC LIMIT 30", ReadDuel, me.Id, Time - 7 * 86400)
                .Where(d => !Blocked(me.Id, d.Player) && !(d.Target > 0 && Blocked(me.Id, d.Target == me.Id ? d.Player : d.Target))).Select(d => Fill(me, d)).ToList());

        void SaveResult(string code, Player p, Score s, string moves)
        {
            Run("INSERT INTO results VALUES($1,$2,$3,$4,$5,$6,1,$7,$8) ON CONFLICT(code,player) DO UPDATE SET tries=tries+1", code, p.Id, s.Total, s.Stars, s.Combo, s.Quiet, moves, Time);
            Run("UPDATE results SET score=$3, stars=$4, combo=$5, quiet=$6, moves=$7, at=$8 WHERE code=$1 AND player=$2 AND score<$3", code, p.Id, s.Total, s.Stars, s.Combo, s.Quiet, moves, Time);
        }

        string Open(Player p, long target, string parent, Board board, string print = null)
        {
            if (Number("SELECT count(*) FROM challenges WHERE player=$1 AND revoked=0 AND expires>$2", p.Id, Time) >= MaxOpenInvites) throw new Refused(429, "limit");
            string code = NewCode();
            Run("INSERT INTO challenges(code,player,target,parent,number,seed,rules,print,created,expires) VALUES($1,$2,$3,$4,$5,$6,$7,$8,$9,$10)",
                code, p.Id, target > 0 ? target : (object)null, parent, board.Number, board.Seed, Boards.Rules, print ?? PrintOf(board), Time, Time + ChallengeDays * 86400L);
            return code;
        }

        /// <summary>Publica a marca de quem desafia, já conferida. Chamar dentro de Once.</summary>
        public Duel NewChallenge(Player me, Run run, string to = null)
        {
            // Direto para um amigo: só ele vê e responde.
            var friend = string.IsNullOrEmpty(to) ? null : Other(me, to);
            if (friend != null && friend.Invites == "none") throw new Refused(403, "closed");
            if (run.Number < 1 || run.Number > LevelGenerator.LevelCount || run.Seed > 50000000) throw new Refused(400, "board");
            // Só tabuleiros que o servidor conhece: a campanha e os da semana atual.
            var board = new Board(run.Number, run.Seed);
            if (!board.Campaign && !Enumerable.Range(0, Boards.WeeklyLevels.Length).Any(i => Boards.Weekly(Week, i).Equals(board)) && Number("SELECT count(*) FROM challenges WHERE number=$1 AND seed=$2", board.Number, board.Seed) == 0)
                throw new Refused(400, "board");
            var score = Judge(board, run);
            string code = Open(me, friend?.Id ?? 0, null, board, run.Print);
            SaveResult(code, me, score, run.Moves);
            return Fill(me, Find(me, code));
        }

        /// <summary>Tentativas livres até o prazo; vale a melhor. A marca de quem criou não muda mais, a não ser em revanche. Chamar dentro de Once.</summary>
        public Duel Play(Player me, string code, Run run)
        {
            var d = Find(me, code);
            if (d.Revoked) throw new Refused(410, "revoked");
            if (d.Expires <= Time) throw new Refused(410, "expired");
            if (me.Id == d.Player && d.Parent == "") throw new Refused(409, "self");
            if (d.Rules != Boards.Rules) throw new Refused(409, "version");
            SaveResult(code, me, Judge(new Board(d.Number, d.Seed), run, d.Print), run.Moves);
            return Fill(me, d);
        }

        /// <summary>Um tabuleiro novo, da mesma dificuldade, que nenhum dos dois jogou. Chamar dentro de Once.</summary>
        public Duel Rematch(Player me, string code)
        {
            var d = Fill(me, Find(me, code));
            // Quem criou revida quem respondeu melhor; os outros revidam quem criou.
            long other = me.Id != d.Player ? d.Player : d.Target > 0 ? d.Target : d.Results.FirstOrDefault(r => r.Who.Id != me.Id)?.Who.Id ?? 0;
            if (other == 0 || !d.Results.Any(r => r.Who.Id == me.Id)) throw new Refused(409, "early");
            if (Blocked(me.Id, other)) throw new Refused(404, "unknown");
            var them = Load(other);
            if (them.Invites == "none" || (them.Invites == "friends" && !AreFriends(other, me.Id) && Number("SELECT count(*) FROM results WHERE code=$1 AND player=$2", code, other) == 0)) throw new Refused(403, "closed");
            // Se um dos dois já pediu a revanche deste desafio, é a mesma.
            var same = Word("SELECT code FROM challenges WHERE parent=$1 AND revoked=0 AND expires>$4 AND ((player=$2 AND target=$3) OR (player=$3 AND target=$2))", code, me.Id, other, Time);
            string next = same ?? Open(me, other, code, new Board(d.Number, 40000000 + RandomNumberGenerator.GetInt32(9000000)));
            return Fill(me, Find(me, next));
        }

        // ---------------------------------------------------------------- progresso guardado

        public (int rev, string data) Save(Player p) => Do(() => List("SELECT rev,data FROM saves WHERE player=$1", r => (r.GetInt32(0), r.GetString(1)), p.Id).FirstOrDefault());

        /// <summary>Só troca se o aparelho partiu da última versão. ok falso devolve a que está guardada, para o jogador escolher.</summary>
        public (bool ok, int rev, string data) PutSave(Player p, int from, string data) => Do(() =>
        {
            if (data == null || data.Length > 400000 || !data.StartsWith("honk1")) throw new Refused(400, "save");
            var old = List("SELECT rev,data FROM saves WHERE player=$1", r => (rev: r.GetInt32(0), data: r.GetString(1)), p.Id).FirstOrDefault();
            if (old.rev != from) return (false, old.rev, old.data);
            Run("INSERT INTO saves VALUES($1,$2,$3,$4) ON CONFLICT(player) DO UPDATE SET rev=excluded.rev, data=excluded.data, at=excluded.at", p.Id, old.rev + 1, data, Time);
            return (true, old.rev + 1, null);
        });
    }
}
