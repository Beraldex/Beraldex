using System;

namespace FugaLotada.Core
{
    /// <summary>Pontos de encaixe da decoração. Os números são guardados no progresso: acrescente só no fim.</summary>
    public enum Slot { Flag, TreeLeft, TreeRight, Floor, Light, Statue, Vehicle, Dog }

    /// <summary>
    /// Decoração do refúgio: cada ponto aceita uma peça da sua lista, 0 é "nada". Não custa nada e não muda nenhuma regra.
    /// </summary>
    public sealed partial class Progress
    {
        /// <summary>Quantas peças cada ponto tem, sem contar o vazio.</summary>
        public static readonly int[] DecorCount = { 4, 4, 4, 3, 3, 3, 4, 3 };
        public static int Slots => DecorCount.Length;

        public int Decor(Slot s) => Clamp(s, store.Get("decor" + (int)s, 0));
        static int Clamp(Slot s, int option) => option < 0 || option > DecorCount[(int)s] ? 0 : option;

        public int[] DecorNow()
        {
            var all = new int[Slots];
            for (int i = 0; i < all.Length; i++) all[i] = Decor((Slot)i);
            return all;
        }

        /// <summary>O que libera cada peça: conquistas, história e eventos.</summary>
        public bool DecorOpen(Slot s, int option)
        {
            if (option == 0) return true;
            if (option < 0 || option > DecorCount[(int)s]) return false;
            switch (s)
            {
                case Slot.Flag: return option == 1 || option == 2 && Unlocked > 20 || option == 3 && RescueTeam || option == 4 && Champion;
                case Slot.TreeLeft:
                case Slot.TreeRight: return option == 1 && Built(Tent) || option == 2 && Built(Garden) || option == 3 && TripsMade >= 5 || option == 4 && TripsMade >= 10;
                case Slot.Floor: return option == 1 && Built(House) || option == 2 && UpgradeLevel(Upgrade.Workshop) > 0 || option == 3 && Built(Fountain);
                case Slot.Light: return option == 1 && Built(Campfire) || option == 2 && Built(Generator) || option == 3 && Celebrated;
                case Slot.Statue: return option == 1 && StarTotals().local >= 30 || option == 2 && CallsAnswered >= 3 || option == 3 && Met(Resident.Max);
                case Slot.Vehicle: return option == 1 && Met(Resident.Marcos) || option == 2 && Story >= 3 || option == 3 && TripsTo(Trip.Airport) > 0 || option == 4 && GuardPost;
                default: return Met(Resident.Max) && (option == 1 || option == 2 && Trained(Resident.Max) || option == 3 && SceneSeen(Scene.MaxFamily));
            }
        }

        /// <summary>
        /// Confirma a composição inteira e guarda a anterior para poder voltar. Peça ainda fechada não entra:
        /// o ponto fica como estava. Falso se nada mudou.
        /// </summary>
        public bool Decorate(int[] plan)
        {
            var before = DecorNow();
            var next = (int[])before.Clone();
            for (int i = 0; i < next.Length && i < plan.Length; i++) if (DecorOpen((Slot)i, plan[i])) next[i] = plan[i];
            bool same = true;
            for (int i = 0; i < next.Length; i++) same &= next[i] == before[i];
            if (same) return false;
            for (int i = 0; i < next.Length; i++) { store.Set("decorOld" + i, before[i]); store.Set("decor" + i, next[i]); }
            store.Set("decorSaved", 1);
            return true;
        }

        public bool CanRestoreDecor => store.Get("decorSaved", 0) == 1;
        /// <summary>A disposição anterior à última confirmação.</summary>
        public int[] DecorBefore()
        {
            var all = new int[Slots];
            for (int i = 0; i < all.Length; i++) all[i] = Clamp((Slot)i, store.Get("decorOld" + i, 0));
            return all;
        }

        // Prêmios que só o servidor concede. Aqui fica a lembrança deles, para a peça continuar liberada sem conexão.
        public bool RescueTeam => store.Get("cityTeam", 0) == 1;
        public bool Champion => store.Get("cityCup", 0) == 1;
        public void Awarded(bool team, bool cup)
        {
            if (team && !RescueTeam) store.Set("cityTeam", 1);
            if (cup && !Champion) store.Set("cityCup", 1);
        }

        /// <summary>Alimentos de presente. Cabem acima do limite e esperam guardados até a Horta existir.</summary>
        public void AddFood(int amount) { if (amount > 0) store.Set("cityFood", Food + amount); }
    }

    /// <summary>
    /// A aparência da cidade e mais nada: é só isto que um amigo recebe numa visita. Sem moedas, itens, fases, horários ou expedições.
    /// </summary>
    public sealed class CityLook
    {
        public int Built, Story, Lights, Met, Marks, Garden, Tower, Workshop, Copter;
        public int[] Spot = new int[6], Decor = new int[Progress.Slots];

        // Marcas: o que a história deixou no cenário.
        public const int Party = 1, Family = 2, Trained = 4, Escorted = 8, Post = 16, Camp = 32, Found = 64, Signal = 128;
        public bool Has(int mark) => (Marks & mark) != 0;

        const int Version = 1;
        static readonly int[] Most = { Version, 12, 4, 3, 63, 255, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3 };

        public static CityLook Of(Progress p)
        {
            var c = new CityLook
            {
                Built = p.BuiltCount, Story = p.StoryReady ? Math.Min(3, p.Story) : -1, Lights = p.Lights,
                Garden = p.UpgradeLevel(Upgrade.Garden), Tower = p.UpgradeLevel(Upgrade.Tower), Workshop = p.UpgradeLevel(Upgrade.Workshop),
                Copter = p.CopterParts, Decor = p.DecorNow(),
                Marks = (p.Celebrated ? Party : 0) | (p.MissionWon(Special.Radio) && !p.SceneReady(Scene.Radio) ? Family : 0) | (p.MissionWon(Special.Training) ? Trained : 0)
                    | (p.Met(Resident.Marcos) ? Escorted : 0) | (p.GuardPost ? Post : 0) | (p.SceneSeen(Scene.HelenaCamp) ? Camp : 0)
                    | (p.SceneSeen(Scene.MaxFamily) ? Found : 0) | (p.SceneSeen(Scene.SofiaRadio) ? Signal : 0)
            };
            for (int i = 0; i < 6; i++) { if (p.Met((Resident)i)) c.Met |= 1 << i; c.Spot[i] = p.SpotOf((Resident)i); }
            return c;
        }

        public string Encode()
        {
            var n = new[] { Version, Built, Story + 1, Lights, Met, Marks, Garden, Tower, Workshop, Copter, Spot[0], Spot[1], Spot[2], Spot[3], Spot[4], Spot[5] };
            return string.Join(",", n) + "," + string.Join(",", Decor);
        }

        /// <summary>Null se o texto não é uma aparência válida. O servidor guarda só o que passa por aqui.</summary>
        public static CityLook Parse(string text)
        {
            if (string.IsNullOrEmpty(text) || text.Length > 200) return null;
            var parts = text.Split(',');
            if (parts.Length != Most.Length + Progress.Slots) return null;
            var n = new int[parts.Length];
            for (int i = 0; i < n.Length; i++)
            {
                int most = i < Most.Length ? Most[i] : Progress.DecorCount[i - Most.Length];
                if (parts[i].Length == 0 || parts[i].Length > 3 || !int.TryParse(parts[i], System.Globalization.NumberStyles.None, null, out n[i]) || n[i] > most) return null;
            }
            if (n[0] != Version) return null;
            var c = new CityLook { Built = n[1], Story = n[2] - 1, Lights = n[3], Met = n[4], Marks = n[5], Garden = n[6], Tower = n[7], Workshop = n[8], Copter = n[9] };
            for (int i = 0; i < 6; i++) c.Spot[i] = n[10 + i];
            for (int i = 0; i < c.Decor.Length; i++) c.Decor[i] = n[Most.Length + i];
            return c;
        }
    }
}
