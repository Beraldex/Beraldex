using System;

namespace FugaLotada.Core
{
    /// <summary>Destinos das expedições. Os números são guardados no progresso: acrescente só no fim.</summary>
    public enum Trip { Market, Workshop, Hospital, Base, Airport, Outpost }
    /// <summary>O que uma expedição promete na saída. A promessa fica guardada e não muda até a volta.</summary>
    public enum Gain { Food, Upgrade, Item, Supply, Post, Copter }
    /// <summary>O que pode ser melhorado, sempre em três níveis.</summary>
    public enum Upgrade { Garden, Tower, Workshop }

    /// <summary>A combinação mostrada antes de enviar e entregue na volta.</summary>
    public struct TripPlan
    {
        public Trip To;
        public Gain Gain;
        /// <summary>Alimentos que voltam, já com o bônus do Max.</summary>
        public int Food;
        /// <summary>O item prometido, ou -1.</summary>
        public int Item;
        public int Cost, Seconds;
        /// <summary>Quem vai: um bit por morador especial. Zero = voluntários.</summary>
        public int Who;
        public bool Goes(Resident r) => (Who >> (int)r & 1) == 1;
    }

    /// <summary>
    /// Expedições, melhorias, treinos e pedidos de socorro. Só uma expedição por vez, ninguém se perde e nada estraga com o tempo.
    /// </summary>
    public sealed partial class Progress
    {
        /// <summary>Segundos desde 1970 em UTC. A tela troca pelo relógio do servidor quando ele é conhecido; os testes controlam.</summary>
        public Func<long> Clock = () => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        /// <summary>
        /// A hora de agora. Se o relógio do aparelho voltou, a expedição volta junto: o tempo que faltava continua o mesmo,
        /// sem apagar nada e sem número negativo.
        /// </summary>
        int Now()
        {
            int now = (int)Math.Min(int.MaxValue, Math.Max(0, Clock())), seen = store.Get("tripSeen", 0);
            if (now < seen && TripOut)
            {
                store.Set("tripStart", Math.Max(0, store.Get("tripStart", 0) - (seen - now)));
                store.Set("tripEnd", Math.Max(0, store.Get("tripEnd", 0) - (seen - now)));
            }
            if (now != seen) store.Set("tripSeen", now);
            return now;
        }

        /// <summary>Um limite diário. O dia só anda para a frente: atrasar o relógio não libera de novo.</summary>
        int UsedToday(string key) => Now() / 86400 > store.Get(key + "Day", 0) ? 0 : store.Get(key + "Used", 0);
        void UseToday(string key)
        {
            int used = UsedToday(key);
            store.Set(key + "Day", Math.Max(store.Get(key + "Day", 0), Now() / 86400));
            store.Set(key + "Used", used + 1);
        }

        // ---------------------------------------------------------------- expedições

        public bool TripsOpen => Built(Tower);
        /// <summary>Há uma expedição na rua ou esperando para ser recebida.</summary>
        public bool TripOut => store.Get("tripTo", 0) > 0;
        public int TripLeft
        {
            get
            {
                int now = Now(); // antes de ler a chegada, que muda junto se o relógio voltou
                return TripOut ? Math.Max(0, store.Get("tripEnd", 0) - now) : 0;
            }
        }
        public bool TripBack => TripOut && TripLeft == 0;
        /// <summary>De 0 a 1, quanto do caminho já foi.</summary>
        public float TripDone
        {
            get
            {
                int left = TripLeft, all = store.Get("tripEnd", 0) - store.Get("tripStart", 0);
                return !TripOut ? 0 : all <= 0 ? 1 : Math.Max(0, Math.Min(1, 1 - left / (float)all));
            }
        }

        public int TripsMade => store.Get("tripId", 0) - (TripOut ? 1 : 0);
        public int TripsTo(Trip t) => store.Get("tripTo" + (int)t, 0);
        public int TripsOf(Resident r) => store.Get("tripOf" + (int)r, 0);
        public bool Away(Resident r) => TripOut && CurrentTrip.Goes(r);

        /// <summary>Nível da Torre que revela o destino.</summary>
        public bool TripSeen(Trip t) => TripsOpen && (t != Trip.Outpost || Has(Perk.Outpost)) && UpgradeLevel(Upgrade.Tower) >= RefugeConfig.TripTower[(int)t];

        public bool GuardPost => store.Get("cityPost", 0) == 1;
        public int CopterParts => Math.Min(RefugeConfig.CopterParts, store.Get("cityCopter", 0));
        public bool Copter => CopterParts >= RefugeConfig.CopterParts;

        /// <summary>O item conhecido de que o jogador tem menos, ou -1.</summary>
        int ScarceItem
        {
            get
            {
                int best = -1;
                for (int i = 0; i < ItemPrices.Length; i++)
                    if (Knows((Item)i) && (best < 0 || Items((Item)i) < Items((Item)best))) best = i;
                return best;
            }
        }

        /// <summary>Tudo o que a tela mostra antes de enviar: é exatamente o que será entregue.</summary>
        public TripPlan PlanTrip(Trip to)
        {
            int i = (int)to;
            var guide = RefugeConfig.TripGuide[i];
            var plan = new TripPlan { To = to, Item = -1, Cost = RefugeConfig.TripFood[i] };
            if (Met(guide)) plan.Who |= 1 << (int)guide;
            if (Met(Resident.Max)) plan.Who |= 1 << (int)Resident.Max;

            float seconds = RefugeConfig.TripMinutes[i] * 60 * (1 - RefugeConfig.WorkshopSpeed * UpgradeLevel(Upgrade.Workshop));
            if (Met(guide) && Trained(guide)) seconds *= 1 - RefugeConfig.TrainedSpeed;
            plan.Seconds = store.Get("tripId", 0) == 0 ? RefugeConfig.FirstTripSeconds : (int)Math.Round(seconds);

            bool today = UsedToday("trip" + i) > 0;
            if (to == Trip.Workshop) plan.Gain = Gain.Upgrade;
            else if (to == Trip.Base && !GuardPost) plan.Gain = Gain.Post;
            else if (to == Trip.Airport && !Copter) plan.Gain = Gain.Copter;
            else if (to == Trip.Base && !today) plan.Gain = Gain.Supply;
            else if (to != Trip.Market && !today && ScarceItem >= 0) { plan.Gain = Gain.Item; plan.Item = ScarceItem; }
            if (to == Trip.Market) plan.Food = RefugeConfig.MarketFood + (UpgradeLevel(Upgrade.Garden) >= 2 ? 1 : 0);
            else if (plan.Gain == Gain.Food) plan.Food = plan.Cost + 1; // o prêmio do dia já saiu: volta mais comida do que foi
            if (plan.Goes(Resident.Max)) plan.Food += RefugeConfig.MaxFood + (Trained(Resident.Max) ? 1 : 0);
            return plan;
        }

        public bool CanSend(Trip to) => !TripOut && TripSeen(to) && Food >= RefugeConfig.TripFood[(int)to];

        /// <summary>Envia e cobra uma vez. Um segundo toque encontra a expedição na rua e não faz nada.</summary>
        public bool Send(Trip to)
        {
            if (!CanSend(to)) return false;
            var plan = PlanTrip(to);
            int now = Now();
            store.Set("tripId", store.Get("tripId", 0) + 1);
            store.Set("tripVer", RefugeConfig.TripVersion);
            store.Set("tripGain", (int)plan.Gain);
            store.Set("tripItem", plan.Item + 1);
            store.Set("tripFood", plan.Food);
            store.Set("tripCost", plan.Cost);
            store.Set("tripWho", plan.Who);
            store.Set("tripStart", now);
            store.Set("tripEnd", now + plan.Seconds);
            if (plan.Gain == Gain.Item || plan.Gain == Gain.Supply) UseToday("trip" + (int)to);
            store.Set("cityFood", Food - plan.Cost);
            store.Set("tripTo", (int)to + 1);
            return true;
        }

        /// <summary>A expedição que está na rua, como foi prometida.</summary>
        public TripPlan CurrentTrip => new TripPlan
        {
            To = (Trip)Math.Max(0, Math.Min((int)Trip.Outpost, store.Get("tripTo", 1) - 1)),
            Gain = (Gain)store.Get("tripGain", 0), Food = store.Get("tripFood", 0), Item = store.Get("tripItem", 0) - 1,
            Cost = store.Get("tripCost", 0), Who = store.Get("tripWho", 0), Seconds = store.Get("tripEnd", 0) - store.Get("tripStart", 0)
        };

        /// <summary>
        /// Recebe quem voltou. Entrega uma vez: a primeira coisa é marcar a expedição como recebida.
        /// Comida e suprimento de expedição cabem sempre, mesmo acima do limite, para nada se perder.
        /// </summary>
        public Haul Receive()
        {
            var haul = new Haul();
            if (!TripBack) return haul;
            var trip = CurrentTrip;
            store.Set("tripTo", 0);
            int to = (int)trip.To;
            store.Set("tripTo" + to, store.Get("tripTo" + to, 0) + 1);
            for (int r = 0; r < 6; r++) if (trip.Goes((Resident)r)) store.Set("tripOf" + r, store.Get("tripOf" + r, 0) + 1);
            store.Set("tripScore", TripScore + (trip.Gain == Gain.Upgrade ? 2 : 1));
            AddEffort(trip.To == Trip.Workshop && Has(Perk.Recycling) ? RecycledEffort : TripEffort, trip.To);
            haul.Food = trip.Food;
            store.Set("cityFood", Food + trip.Food);
            if (trip.Gain == Gain.Supply) { store.Set("cityStock", Stock + 1); haul.Supplies = 1; }
            else if (trip.Gain == Gain.Post) store.Set("cityPost", 1);
            else if (trip.Gain == Gain.Copter) store.Set("cityCopter", store.Get("cityCopter", 0) + 1);
            else if (trip.Gain == Gain.Item && trip.Item >= 0 && trip.Item < ItemPrices.Length) { AddItem((Item)trip.Item, 1); haul.Add(trip.Item); }
            return haul;
        }

        // ---------------------------------------------------------------- melhorias

        /// <summary>Quanto as expedições já somaram. Nunca é gasto: abre as melhorias em ordem.</summary>
        public int TripScore => store.Get("tripScore", 0);
        public int UpgradeLevel(Upgrade u) => Math.Min(RefugeConfig.UpgradeLevels, store.Get("cityUp" + (int)u, 0));
        int UpgradesMade => UpgradeLevel(Upgrade.Garden) + UpgradeLevel(Upgrade.Tower) + UpgradeLevel(Upgrade.Workshop);

        public static readonly int[] UpgradePlace = { Garden, Tower, Well };
        /// <summary>A Oficina precisa do Nando, que é quem a monta.</summary>
        public bool UpgradeOpen(Upgrade u) => Built(Generator) && Built(UpgradePlace[(int)u]) && (u != Upgrade.Workshop || Met(Resident.Nando));
        public bool UpgradeFull(Upgrade u) => UpgradeLevel(u) >= RefugeConfig.UpgradeLevels;
        public int UpgradeFood(Upgrade u) => UpgradeFull(u) ? 0 : RefugeConfig.UpgradeFood[UpgradeLevel(u)];
        /// <summary>Pontos de expedição que ainda faltam para a próxima melhoria, qualquer que seja.</summary>
        public int UpgradeWait => UpgradesMade >= RefugeConfig.UpgradeScore.Length ? 0 : Math.Max(0, RefugeConfig.UpgradeScore[UpgradesMade] - TripScore);
        public bool CanUpgrade(Upgrade u) => UpgradeOpen(u) && !UpgradeFull(u) && UpgradeWait == 0 && Food >= UpgradeFood(u);

        /// <summary>from: o nível que a tela mostrava. Um toque repetido já encontra outro nível e não paga de novo.</summary>
        public bool Improve(Upgrade u, int from)
        {
            if (from != UpgradeLevel(u) || !CanUpgrade(u)) return false;
            store.Set("cityFood", Food - UpgradeFood(u));
            store.Set("cityUp" + (int)u, from + 1);
            return true;
        }

        // ---------------------------------------------------------------- treinos e pedidos de socorro

        public static Special TrainingOf(Resident r) => Special.TrainNando + (int)r;
        public bool Trained(Resident r) => MissionWon(TrainingOf(r));
        public static bool IsCall(Special s) => s >= Special.CallHospital && s <= Special.CallNight;
        public static bool IsTraining(Special s) => s >= Special.TrainNando && s <= Special.TrainMax;

        public bool CallsOpen => Built(Antenna) && MissionWon(Special.Radio);
        /// <summary>O pedido que está no ar agora. Muda quando é atendido ou quando o jogador prefere ouvir outro.</summary>
        public Special CallNow => Special.CallHospital + store.Get("callTurn", 0) % 3;
        public void NextCall() { if (CallsOpen) store.Set("callTurn", (store.Get("callTurn", 0) + 1) % 3); }
        public int CallsAnswered => store.Get("callDone", 0);
    }
}
