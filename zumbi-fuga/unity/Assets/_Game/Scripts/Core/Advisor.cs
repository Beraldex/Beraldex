using System;
using System.Collections.Generic;

namespace FugaLotada.Core
{
    /// <summary>Por que a partida acabou. A ordem é a dos textos "why0", "why1"...</summary>
    public enum LossCause { Honk, Wait, Alarm, KeyLeft, LastSpot, Stuck }

    public struct LossReport
    {
        public LossCause Cause;
        public int Escaped, Missing;
        /// <summary>Um carro que ainda vencia a fase, conferido até o fim, ou -1; e em que jogada.</summary>
        public int BetterCar, BetterMove;
    }

    /// <summary>Procura saídas a partir do estado real e explica derrotas. Não muda a partida.</summary>
    public static class Advisor
    {
        /// <summary>Algum carro pode ser solto agora, com vaga e saída livres.</summary>
        public static bool CanMove(GameState g, int id) => !g.HasLeft(id) && !g.IsLocked(id) && !g.HasZombie(id) && !g.IsGated(id) && g.IsExitClear(id);

        /// <summary>Ninguém pode sair, mesmo com vaga sobrando: a partida não anda mais.</summary>
        public static bool Stuck(GameState g)
        {
            if (g.Status != GameStatus.Playing) return false;
            foreach (var car in g.Level.Cars) if (CanMove(g, car.Id)) return false;
            return true;
        }

        /// <summary>
        /// Um aviso para as poucas vagas, ou null. "hint_key": dá para soltar uma chave enquanto há até duas vagas
        /// (fora das fases difíceis). "hint_last": resta uma vaga, e parte dos carros livres travaria a fase.
        /// Medido em ferramentas -- avisos: a chave cedo ajuda quem planeja pouco; na última vaga já costuma ser tarde.
        /// </summary>
        public static string Hint(GameState g)
        {
            int free = g.OpenSlots - g.Slots.Count;
            if (g.Status != GameStatus.Playing || g.Level.Number < Balance.HintsFrom || free > 2 || g.Slots.Count == 0) return null;
            if (!g.Level.Hard)
                foreach (var car in g.Level.Cars)
                    if (!g.HasLeft(car.Id) && g.IsLocked(car.Id) && CanMove(g, car.KeyCarId)) return "hint_key";
            if (free != 1) return null;
            bool trap = false, safe = false;
            foreach (var car in g.Level.Cars)
            {
                if (!CanMove(g, car.Id)) continue;
                var next = g.Clone();
                next.Tap(car.Id);
                if (next.Status == GameStatus.LostJam) trap = true; else safe = true;
            }
            return trap && safe ? "hint_last" : null;
        }

        /// <summary>O carro que leva a chave de um carro trancado da cor que está na frente da fila, ou -1.</summary>
        static int KeyWanted(GameState g)
        {
            if (g.Boarded >= g.QueueLength) return -1;
            foreach (var car in g.Level.Cars)
                if (!g.HasLeft(car.Id) && g.IsLocked(car.Id) && car.Color == g.ColorAt(g.Boarded)) return car.KeyCarId;
            return -1;
        }

        public static LossReport Explain(GameState g, int budget = 12000)
        {
            var report = new LossReport { BetterCar = -1, Escaped = g.Boarded };
            foreach (var p in g.Slots) report.Escaped -= p.Filled;
            report.Missing = g.QueueLength - report.Escaped;
            report.Cause = g.Status == GameStatus.LostHorde
                ? g.HonkNoise >= g.WaitNoise && g.HonkNoise >= g.AlarmNoiseMade ? LossCause.Honk : g.AlarmNoiseMade > g.WaitNoise ? LossCause.Alarm : LossCause.Wait
                : KeyWanted(g) >= 0 ? LossCause.KeyLeft
                : g.Status == GameStatus.LostJam ? LossCause.LastSpot : LossCause.Stuck;

            // Volta jogada por jogada até achar um ponto em que a fase ainda tinha saída.
            if (g.Altered || g.Moves.Count == 0) return report;
            int each = Math.Max(500, budget / 6);
            for (int back = 1; back <= Math.Min(6, g.Moves.Count); back++)
            {
                var before = new GameState(g.Level);
                for (int i = 0; i < g.Moves.Count - back; i++) before.Tap(g.Moves[i]);
                var path = Solve(before, each);
                if (path == null) continue;
                report.BetterCar = path[0];
                report.BetterMove = g.Moves.Count - back + 1;
                break;
            }
            return report;
        }

        /// <summary>
        /// Uma ordem de carros que vence a partir daqui, ou null se não achou dentro do limite de tentativas.
        /// O resultado é sempre conferido com as regras reais.
        /// </summary>
        public static List<int> Solve(GameState start, int budget)
        {
            var path = new List<int>();
            var seen = new HashSet<ulong>();
            if (start.Status != GameStatus.Playing || !Search(start, ref budget, path, seen)) return null;
            path.Reverse();
            var check = start.Clone();
            foreach (int id in path) if (check.Tap(id) != TapResult.Moved) return null;
            return check.Status == GameStatus.Won ? path : null;
        }

        static bool Search(GameState g, ref int budget, List<int> path, HashSet<ulong> seen)
        {
            if (!seen.Add(Key(g))) return false;
            var options = new List<(double score, int id, GameState next)>();
            foreach (var car in g.Level.Cars)
            {
                if (!CanMove(g, car.Id)) continue;
                if (--budget < 0) return false;
                var next = g.Clone();
                if (next.Tap(car.Id) != TapResult.Moved) continue;
                if (next.Status == GameStatus.Won) { path.Add(car.Id); return true; }
                if (next.Status != GameStatus.Playing) continue;
                double wait = 0;
                foreach (var p in next.Slots) wait += g.Level.Cars[p.CarId].Capacity - p.Filled;
                options.Add((next.Boarded * .5 - next.Horde * 6 - next.Slots.Count * 8 - wait * .5, car.Id, next));
            }
            options.Sort((a, b) => b.score != a.score ? b.score.CompareTo(a.score) : a.id.CompareTo(b.id));
            foreach (var o in options)
                if (Search(o.next, ref budget, path, seen)) { path.Add(o.id); return true; }
            return false;
        }

        static ulong Key(GameState g)
        {
            ulong h = 14695981039346656037;
            void Add(int v) => h = (h ^ (uint)v) * 1099511628211;
            foreach (var car in g.Level.Cars) Add(g.HasLeft(car.Id) ? 1 : 2);
            Add(g.Boarded); Add(g.Horde);
            foreach (var p in g.Slots) { Add(p.CarId); Add(p.Filled); }
            return h;
        }
    }

    /// <summary>
    /// A dica guiada: aponta um carro que ainda leva a uma saída conferida até o fim, só quando a escolha importa
    /// (poucas vagas e alguma opção sem saída conhecida). Mostra uma jogada, nunca a solução inteira.
    /// Confere um carro por chamada, para caber entre dois quadros.
    /// </summary>
    public sealed class Guide
    {
        public const int Spots = 3, Budget = 1500;
        readonly GameState game;
        int next, good = -1, most = -1;
        bool risky;

        public Guide(GameState game) { this.game = game; }

        /// <summary>Terminou de olhar: Car é a dica, ou -1 se nenhuma faz falta agora.</summary>
        public bool Done { get; private set; }
        public int Car => Done && risky ? good : -1;

        public void Step()
        {
            if (Done) return;
            if (game.Status != GameStatus.Playing || game.Slots.Count == 0 || game.OpenSlots - game.Slots.Count > Spots) { Done = true; return; }
            while (next < game.Level.Cars.Length && !Advisor.CanMove(game, next)) next++;
            if (next >= game.Level.Cars.Length) { Done = true; return; }
            int id = next++;
            var after = game.Clone();
            after.Tap(id);
            if (after.Status != GameStatus.Won && Advisor.Solve(after, Budget) == null) { risky = true; return; }
            // Entre as que servem, a que embarca mais gente já: é a que dá para entender olhando a fila.
            if (after.Boarded > most) { most = after.Boarded; good = id; }
        }

        public static int Point(GameState game)
        {
            var guide = new Guide(game);
            while (!guide.Done) guide.Step();
            return guide.Car;
        }
    }
}
