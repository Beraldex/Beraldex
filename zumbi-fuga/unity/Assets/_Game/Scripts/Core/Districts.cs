using System;
using System.Collections.Generic;

namespace FugaLotada.Core
{
    /// <summary>
    /// A cidade além do primeiro assentamento. Uma região anda só com a maior sequência de fases vencidas a partir da 1:
    /// fase liberada não conta, e quase tudo aqui é calculado do progresso em vez de guardado.
    /// </summary>
    public sealed partial class Progress
    {
        int won;

        /// <summary>A maior fase N em que todas as fases de 1 a N foram vencidas.</summary>
        public int Won
        {
            get
            {
                if (won > 0 && Stars(won) == 0) won = 0; // o progresso foi trocado por outro
                while (won < LevelGenerator.LevelCount && Stars(won + 1) > 0) won++;
                return won;
            }
        }

        /// <summary>A campanha terminou de verdade: a última fase foi vencida, não só liberada.</summary>
        public bool Finished => Won == LevelGenerator.LevelCount;
        /// <summary>Uma fase antiga ficou sem vitória e segura as regiões, ou 0.</summary>
        public int MissingLevel => !Finished && Won + 1 < Unlocked ? Won + 1 : 0;

        /// <summary>A região da próxima fase; depois da última, continua na última.</summary>
        public Region RegionNow => Regions.Of(Math.Min(Won + 1, LevelGenerator.LevelCount));
        public bool RegionOpen(Region r) => r.No == 1 || Won >= r.From;
        public bool RegionDone(Region r) => Won >= r.To;
        public bool Reached(Mark m) => Won >= m.Level;
        public bool Has(Perk perk) => Won >= Regions.Of(perk).Level;

        /// <summary>O próximo marco de toda a cidade, ou null quando não há mais.</summary>
        public Mark NextMark
        {
            get
            {
                foreach (var m in Regions.Marks) if (!Reached(m)) return m;
                return null;
            }
        }

        /// <summary>De 0 a 1, quanto da região já foi vencido.</summary>
        public float RegionPart(Region r) => Math.Max(0, Math.Min(1, (Won - r.From + 1) / (float)(r.To - r.From + 1)));

        /// <summary>Etapas de uma obra: 0 ainda longe, 1 terreno limpo, 2 materiais, 3 estrutura, 4 telhado, 5 luzes, 6 aberta.</summary>
        public const int Ready = 6;
        public int WorkStage(Mark m) => WorkStage(m, Won);

        /// <summary>A obra avança uma etapa a cada cinco vitórias depois do marco anterior.</summary>
        public static int WorkStage(Mark m, int won)
        {
            if (won >= m.Level) return Ready;
            var region = Regions.Of(m);
            int before = region.From - 1;
            foreach (var other in region.Marks) if (other.Level < m.Level) before = Math.Max(before, other.Level);
            if (won < before || won < region.From) return 0;
            int steps = (m.Level - before + 4) / 5;
            return Math.Min(Ready - 1, 1 + (won - before) / 5 * 5 / steps);
        }

        // ---------------------------------------------------------------- progresso antigo e visitas

        /// <summary>
        /// Abre de uma vez tudo o que um progresso avançado já merecia, sem pagar nada pelo passado.
        /// Pode ser chamado sempre; só age uma vez por progresso.
        /// </summary>
        public void PrepareRegions()
        {
            if (store.Get("xV", 0) >= 1) return;
            store.Set("xV", 1);
            if (Won <= Regions.All[0].To) return;
            store.Set("xWelcome", 1);
            store.Set("xSeen", Won);
            store.Set("xLook", Won);
        }

        /// <summary>O resumo único para quem já tinha passado dos marcos.</summary>
        public bool WelcomeBack => store.Get("xWelcome", 0) == 1;
        public void SeeWelcome() => store.Set("xWelcome", 0);

        /// <summary>Até que fase a região já foi mostrada: o que mudou depois disso aparece com animação.</summary>
        public int LookedAt => store.Get("xLook", 0);
        public void Look() { if (Won > LookedAt) store.Set("xLook", Won); }

        /// <summary>A cena mais nova desta região que ainda não se contou sozinha. Só uma por visita; as anteriores ficam na ficha da obra.</summary>
        public Mark Waiting(Region r)
        {
            int seen = store.Get("xSeen", 0);
            for (int i = r.Marks.Length - 1; i >= 0; i--) if (r.Marks[i].Level > seen && Reached(r.Marks[i])) return Told(r.Marks[i]) ? null : r.Marks[i];
            return null;
        }

        public void Present(Mark m) { if (m.Level > store.Get("xSeen", 0)) store.Set("xSeen", m.Level); }

        static string ToldKey(Mark m) => "xTold" + m.No / 30;
        /// <summary>A cena do marco já foi vista até o fim ou pulada. Não tem nada a ver com prêmio.</summary>
        public bool Told(Mark m) => Bit(ToldKey(m), m.No % 30);
        public void Tell(Mark m) { if (Reached(m)) { Present(m); Mark(ToldKey(m), m.No % 30); } }

        /// <summary>A região que o aviso do menu deve abrir, ou null se não há novidade fora do primeiro assentamento.</summary>
        public Region RegionWithNews
        {
            get
            {
                for (int i = Regions.All.Length - 1; i > 0; i--) if (Waiting(Regions.All[i]) != null) return Regions.All[i];
                return null;
            }
        }

        /// <summary>Para onde o botão da cidade leva: a novidade mais nova, depois o refúgio, depois a região da próxima fase.</summary>
        public Region BestVisit => RegionWithNews ?? (RefugeNews || !RegionOpen(Regions.All[1]) ? Regions.All[0] : LastOpen);
        Region LastOpen
        {
            get
            {
                for (int i = Regions.All.Length - 1; i > 0; i--) if (RegionOpen(Regions.All[i])) return Regions.All[i];
                return Regions.All[0];
            }
        }
        public bool CityNews => RefugeNews || RegionWithNews != null || WelcomeBack;

        // ---------------------------------------------------------------- escolhas de aparência

        /// <summary>1 a 3, ou 0 se o jogador ainda não escolheu (vale a primeira).</summary>
        public int Chosen(Pick p) => store.Get("xPick", 0) >> 2 * (int)p & 3;
        public int Style(Pick p) => Math.Max(1, Chosen(p));
        public bool PickOpen(Pick p) => Reached(Regions.Of(p));
        /// <summary>De graça e quantas vezes quiser.</summary>
        public bool Choose(Pick p, int option)
        {
            if (!PickOpen(p) || option < 1 || option > Regions.Options || option == Chosen(p)) return false;
            store.Set("xPick", store.Get("xPick", 0) & ~(3 << 2 * (int)p) | option << 2 * (int)p);
            return true;
        }

        // ---------------------------------------------------------------- trabalhos que andam com vitórias

        /// <summary>Pontos que uma expedição soma ao trabalho em andamento; com a reciclagem, a da Oficina vale mais.</summary>
        public const int TripEffort = 2, RecycledEffort = 3;

        public int Points(Project p) => Math.Min(p.Need, store.Get("xP" + p.No, 0));
        public bool ProjectDone(Project p) => Points(p) >= p.Need;
        /// <summary>O trabalho escolhido na região, ou null.</summary>
        public Project Working(Region r)
        {
            int i = store.Get("xWork" + r.No, 0) - 1;
            return i >= 0 && i < r.Projects.Length ? r.Projects[i] : null;
        }

        /// <summary>Vitórias (e expedições) que ainda não foram para nenhum trabalho.</summary>
        public int Effort(Region r)
        {
            if (r.Projector == null || !Reached(r.Projector)) return 0;
            int spent = 0;
            foreach (var p in r.Projects) spent += Points(p);
            return Math.Max(0, Math.Min(Won, r.To) - r.Projector.Level + 1 + store.Get("xExtra" + r.No, 0) - spent);
        }

        /// <summary>Escolhe em que trabalhar. O que já foi feito nos outros fica guardado.</summary>
        public bool Work(Region r, Project p)
        {
            int i = Array.IndexOf(r.Projects, p);
            if (i < 0 || r.Projector == null || !Reached(r.Projector) || ProjectDone(p)) return false;
            store.Set("xWork" + r.No, i + 1);
            StepProjects();
            return true;
        }

        /// <summary>Passa o esforço guardado para os trabalhos escolhidos. Repetir não muda nada.</summary>
        public void StepProjects()
        {
            foreach (var r in Regions.All)
            {
                var p = Working(r);
                if (p == null) continue;
                int add = Math.Min(Effort(r), p.Need - Points(p));
                if (add > 0) store.Set("xP" + p.No, Points(p) + add);
            }
        }

        /// <summary>Uma expedição voltou ou uma estrela melhorou: ajuda o primeiro trabalho que ainda precisa.</summary>
        void AddEffort(int amount, Trip? trip = null)
        {
            foreach (var r in Regions.All)
            {
                var p = Working(r);
                if (p == null || ProjectDone(p)) continue;
                if (r.No == 3 && trip != null && trip != Trip.Workshop) continue; // máquinas só andam com peças da Oficina
                store.Set("xExtra" + r.No, store.Get("xExtra" + r.No, 0) + amount);
                StepProjects();
                return;
            }
        }

        // ---------------------------------------------------------------- missões das regiões

        public static bool IsDistrict(Special s) => s >= Special.Families;
        /// <summary>Uma pesquisa são três desafios curtos seguidos.</summary>
        public const int Researches = 3, ResearchSteps = 3;
        public static Special ResearchStep(int research, int step) => Special.Noise1 + research * ResearchSteps + step;
        public int ResearchDone(int research)
        {
            int n = 0;
            for (int i = 0; i < ResearchSteps; i++) if (MissionWon(ResearchStep(research, i))) n++;
            return n;
        }

        // ---------------------------------------------------------------- uma vez por progresso

        /// <summary>Apresentações que aparecem uma vez. Acrescente só no fim.</summary>
        public enum Once { Call100, Scene100, CallFinal, SceneFinal, Quiet, FirstWork }
        public bool Did(Once what) => Bit("xShow", (int)what);
        public void Do(Once what) => Mark("xShow", (int)what);

        // ---------------------------------------------------------------- números de verdade

        int countedTo, countedCars;
        /// <summary>Veículos que saíram nas fases vencidas em sequência. Para vencer, todos os carros da fase precisam sair.</summary>
        public int CarsOut
        {
            get
            {
                if (countedTo > Won) countedTo = countedCars = 0;
                while (countedTo < Won) countedCars += CarTable.Of(++countedTo);
                return countedCars;
            }
        }

        /// <summary>Emblemas permanentes da campanha, pela fase que os libera.</summary>
        public static readonly int[] Badges = { 100, 250, 400, 500, 600, 800, 1000 };
        public int BadgeCount { get { int n = 0; foreach (int b in Badges) if (Won >= b) n++; return n; } }
    }
}
