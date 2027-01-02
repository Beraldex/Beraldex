using System;
using System.Collections.Generic;

namespace FugaLotada.Core
{
    /// <summary>Os números são guardados no progresso: acrescente só no fim.</summary>
    public enum Resident { Nando, Helena, Joao, Marcos, Sofia, Max }
    public enum Special
    {
        Ambulance, Max, Escort, Radio, Training,
        CallHospital, CallRoad, CallNight,                                    // pedidos que se alternam no rádio
        TrainNando, TrainHelena, TrainJoao, TrainMarcos, TrainSofia, TrainMax, // na ordem de Resident
        // missões das regiões, na ordem em que apareceram; cada uma pertence a um marco em Regions
        Families, Convoy, RouteHill, RouteRiver, Corridor, DrillKeys, DrillSpots, DrillAlarm, LastPass,
        Noise1, Noise2, Noise3, Space1, Space2, Space3, Sight1, Sight2, Sight3, Thunder, Silence, Sim1, Sim2, Sim3, Night, Joint, Rail
    }
    /// <summary>O que uma entrega da reserva pode virar: moedas da Fogueira, sinalizador do Poço ou o kit da Enfermaria.</summary>
    public enum Supply { Coins, Flare, Kit }
    /// <summary>Cenas curtas. As duas primeiras são a história da ambulância; as três últimas são episódios encadeados.</summary>
    public enum Scene { None = -1, Nando, Ambulance, Max, Joao, Marcos, Sofia, Helena, Radio, House, HelenaCamp, MaxFamily, SofiaRadio }

    /// <summary>O que o jogador levou numa coleta.</summary>
    public struct Haul
    {
        public int Coins, Food, Supplies;
        public int[] Items;
        public bool Any => Coins > 0 || Food > 0 || Supplies > 0 || Items != null && Array.Exists(Items, n => n > 0);
        public void Add(int item) { Items = Items ?? new int[3]; Items[item]++; }
    }

    /// <summary>
    /// O refúgio funcionando: entregas, alimentos, moradores especiais e missões opcionais.
    /// Tudo é opcional, nada se perde com o tempo e nenhum prêmio sai duas vezes.
    /// </summary>
    public sealed partial class Progress
    {
        // Mesma ordem de Buildings.
        public const int Barricade = 0, Tent = 1, Campfire = 2, Well = 3, Garden = 4, Tower = 5, House = 6, Generator = 7,
            Clinic = 8, School = 9, Antenna = 10, Fountain = 11;

        /// <summary>Onde cada morador especial trabalha, na ordem de Resident.</summary>
        public static readonly int[] Workplace = { Well, Clinic, Garden, Tower, Generator, Tent };
        /// <summary>Construção que abre cada missão, na ordem de Special.</summary>
        public static readonly int[] MissionPlace = { Well, Tent, Tower, Antenna, School, Antenna, Antenna, Antenna, School, School, School, School, School, School };

        public bool Built(int building) => BuiltCount > building;

        bool Bit(string key, int i) => (store.Get(key, 0) >> i & 1) == 1;
        void Mark(string key, int i) => store.Set(key, store.Get(key, 0) | 1 << i);

        /// <summary>Um item só entra nas entregas depois que o jogador o conhece na campanha.</summary>
        public bool Knows(Item item) => store.Get("gift" + (int)item, 0) == 1 || Unlocked > ItemFrom[(int)item];

        // ---------------------------------------------------------------- progresso antigo

        /// <summary>
        /// Prepara um progresso de antes destas funções. Não paga pelo passado: deixa só uma entrega de boas-vindas.
        /// Pode ser chamado sempre; só age uma vez por progresso.
        /// </summary>
        public void PrepareRefuge()
        {
            if (store.Get("cityV", 0) >= 1) return;
            store.Set("cityV", 1);
            if (Rescued == 0) return;
            if (Built(Barricade)) store.Set("cityShield", 1);
            if (Built(Campfire)) store.Set("cityStock", RefugeConfig.WelcomeStock);
            if (Built(Garden)) AddFood(RefugeConfig.WelcomeFood);
        }

        // ---------------------------------------------------------------- novidades da visita

        /// <summary>Pessoas que chegaram e construções que surgiram desde a última visita concluída.</summary>
        public int NewPeople => Math.Max(0, Rescued - store.Get("cityPeople", 0));
        public int SeenBuildings => Math.Min(BuiltCount, store.Get("refugeSeen", 0));
        public void SeeArrivals()
        {
            store.Set("cityPeople", Rescued);
            store.Set("refugeSeen", BuiltCount);
        }

        // ---------------------------------------------------------------- entregas

        public bool ShieldReady => store.Get("cityShield", 0) == 1;
        /// <summary>Fases novas que faltam para a próxima proteção.</summary>
        public int ShieldLeft => Math.Max(1, ShieldEvery - store.Get("cityShieldSteps", 0));
        public int ShieldEvery => Has(Perk.Shield) ? RefugeConfig.ShieldEverySafe : RefugeConfig.ShieldEvery;
        public bool CanTakeShield => ShieldReady && Knows(Item.Barricade);

        public int Stock => store.Get("cityStock", 0);
        public int StockCap => RefugeConfig.StockCap + (Has(Perk.Storage) ? 1 : 0);
        public int StockLeft => RefugeConfig.StockEvery - store.Get("cityStockSteps", 0);

        public int Food => store.Get("cityFood", 0);
        public int FoodCap => (Met(Resident.Joao) ? RefugeConfig.FoodCapJoao : RefugeConfig.FoodCap) + RefugeConfig.GardenRoom * UpgradeLevel(Upgrade.Garden)
            + (Has(Perk.Pantry) ? RefugeConfig.PantryRoom : 0);

        /// <summary>O kit é o item conhecido de que o jogador tem menos.</summary>
        public int KitItem
        {
            get
            {
                int best = -1;
                for (int i = 0; i < ItemPrices.Length; i++) // o Sinalizador já é uma opção à parte
                    if (i != (int)Item.Flare && Knows((Item)i) && (best < 0 || Items((Item)i) < Items((Item)best))) best = i;
                return best;
            }
        }

        public bool Offers(Supply supply) => supply == Supply.Coins ? Built(Campfire)
            : supply == Supply.Flare ? Built(Well) && Knows(Item.Flare)
            : Built(Clinic) && Met(Resident.Helena) && KitItem >= 0;

        /// <summary>A última escolha do jogador, usada pelo "coletar tudo".</summary>
        public Supply Favorite
        {
            get { var s = (Supply)store.Get("cityPick", 0); return Offers(s) ? s : Supply.Coins; }
        }

        public Haul TakeShield()
        {
            var haul = new Haul();
            if (!CanTakeShield) return haul;
            store.Set("cityShield", 0);
            store.Set("cityShieldSteps", 0);
            AddItem(Item.Barricade, 1);
            haul.Add((int)Item.Barricade);
            return haul;
        }

        public Haul TakeStock(Supply supply)
        {
            var haul = new Haul();
            if (Stock == 0 || !Offers(supply)) return haul;
            store.Set("cityStock", Stock - 1);
            store.Set("cityPick", (int)supply);
            GiveStock(supply, ref haul);
            return haul;
        }

        void GiveStock(Supply supply, ref Haul haul)
        {
            if (supply == Supply.Coins)
            {
                store.Set("coins", Coins + RefugeConfig.StockCoins);
                haul.Coins += RefugeConfig.StockCoins;
                return;
            }
            int item = supply == Supply.Flare ? (int)Item.Flare : KitItem;
            AddItem((Item)item, 1);
            haul.Add(item);
        }

        /// <summary>Quantas entregas esperam agora.</summary>
        public int Deliveries => (CanTakeShield ? 1 : 0) + Stock;

        public Haul TakeAll()
        {
            var haul = TakeShield();
            var pick = Favorite;
            while (Stock > 0 && Offers(pick)) { store.Set("cityStock", Stock - 1); GiveStock(pick, ref haul); }
            return haul;
        }

        void StepStock()
        {
            if (!Built(Campfire) || Stock >= StockCap) return;
            int steps = store.Get("cityStockSteps", 0) + 1;
            if (steps >= RefugeConfig.StockEvery) { steps = 0; store.Set("cityStock", Stock + 1); store.Set("cityTurn", 0); }
            store.Set("cityStockSteps", steps);
        }

        void StepFood()
        {
            if (Built(Garden)) store.Set("cityFood", Math.Max(Food, Math.Min(FoodCap, Food + RefugeConfig.FoodPerWin)));
        }

        /// <summary>Uma fase nova foi vencida. builtBefore: só conta para o que já estava de pé. True se algo ficou pronto.</summary>
        bool StepRefuge(int builtBefore)
        {
            int before = Deliveries;
            if (builtBefore > Barricade && !ShieldReady)
            {
                int steps = store.Get("cityShieldSteps", 0) + 1;
                store.Set("cityShieldSteps", steps);
                if (steps >= ShieldEvery) store.Set("cityShield", 1);
            }
            if (builtBefore > Campfire) StepStock();
            if (builtBefore > Garden) StepFood();
            return Deliveries > before;
        }

        // ---------------------------------------------------------------- refeição

        public int Meals => store.Get("cityMeals", 0);
        public bool CanCook => Built(Garden) && Food >= RefugeConfig.MealCost;

        /// <summary>Refeições que ainda rendem moedas hoje. Depois delas, cozinhar é só pela cena.</summary>
        public int MealsPaying => Math.Max(0, RefugeConfig.MealsPerDay - UsedToday("meal"));

        /// <summary>As moedas que a refeição rendeu.</summary>
        public int Cook()
        {
            if (!CanCook) return 0;
            store.Set("cityFood", Food - RefugeConfig.MealCost);
            store.Set("cityMeals", Meals + 1);
            if (MealsPaying == 0) return 0;
            UseToday("meal");
            store.Set("coins", Coins + RefugeConfig.MealCoins);
            return RefugeConfig.MealCoins;
        }

        // ---------------------------------------------------------------- missões

        public int CallFood => RefugeConfig.CallFood + (Has(Perk.Calls) ? 1 : 0);

        public bool MissionOpen(Special s) => IsDistrict(s) ? Reached(Regions.Of(s)) : s == Special.Ambulance ? StoryReady && Story > 0
            : IsCall(s) ? CallsOpen && s == CallNow
            : IsTraining(s) ? Built(School) && MissionWon(Special.Training) && Met((Resident)(s - Special.TrainNando))
            : Built(MissionPlace[(int)s]);
        public bool MissionWon(Special s) => IsDistrict(s) ? Bit("xWon", s - Special.Families) : s == Special.Ambulance ? Story >= 2 : Bit("cityWon", (int)s);

        /// <summary>
        /// Missão vencida. O prêmio sai uma vez só. Cada missão diferente também conta como um passo da reserva e da horta,
        /// no máximo uma vez por entrega, para quem já terminou a campanha continuar tendo o que fazer.
        /// </summary>
        public Haul WinMission(Special s)
        {
            PrepareRefuge();
            var haul = new Haul();
            if (!MissionOpen(s)) return haul;
            if (IsDistrict(s))
            {
                // Um prêmio só, na primeira vez. Repetir é livre e não alimenta a reserva.
                if (MissionWon(s)) return haul;
                Mark("xWon", s - Special.Families);
                var (gift, extra) = RefugeConfig.Prizes[(int)s];
                store.Set("coins", Coins + gift);
                haul.Coins = gift;
                if (extra >= 0) { AddItem((Item)extra, 1); haul.Add(extra); }
                return haul;
            }
            if (IsCall(s))
            {
                // Cada pedido atendido paga o combinado e passa a vez: repetir o mesmo tabuleiro não paga de novo.
                Mark("cityWon", (int)s);
                NextCall();
                store.Set("callDone", CallsAnswered + 1);
                store.Set("cityFood", Food + CallFood);
                haul.Food = CallFood;
            }
            else if (!MissionWon(s))
            {
                var (coins, item) = RefugeConfig.Prizes[(int)s];
                if (s == Special.Ambulance) WinStory();
                else { Mark("cityWon", (int)s); store.Set("coins", Coins + coins); }
                haul.Coins = coins;
                if (item >= 0) { AddItem((Item)item, 1); haul.Add(item); }
            }
            if (!Bit("cityTurn", (int)s) && Stock < StockCap)
            {
                Mark("cityTurn", (int)s);
                int food = Food;
                StepStock();
                StepFood();
                haul.Food += Food - food;
            }
            return haul;
        }

        // ---------------------------------------------------------------- moradores especiais e cenas

        public bool Met(Resident r) => r == Resident.Nando ? Story > 0 : Bit("cityMet", (int)r);

        /// <summary>A construção dele já existe, então dá para procurá-lo.</summary>
        public bool CanFind(Resident r) => Built(Workplace[(int)r]);

        static Resident Arriving(Scene scene)
        {
            switch (scene)
            {
                case Scene.Joao: return Resident.Joao;
                case Scene.Marcos: return Resident.Marcos;
                case Scene.Sofia: return Resident.Sofia;
                case Scene.Helena: return Resident.Helena;
                default: return Resident.Max;
            }
        }

        /// <summary>Uma cena que já pode ser vista e ainda não foi. Fechar o jogo no meio não perde nada: ela continua aqui.</summary>
        public bool SceneReady(Scene scene)
        {
            switch (scene)
            {
                case Scene.Nando: return StoryReady && Story == 0;
                case Scene.Ambulance: return StoryReady && Story == 2;
                case Scene.Max: return Built(Tent) && MissionWon(Special.Max) && !Met(Resident.Max);
                case Scene.Joao: return Built(Garden) && Meals > 0 && !Met(Resident.Joao);
                case Scene.Marcos: return Built(Tower) && MissionWon(Special.Escort) && !Met(Resident.Marcos);
                case Scene.Sofia: return Built(Generator) && Lights > 0 && !Met(Resident.Sofia);
                case Scene.Helena: return Built(Clinic) && Story >= 2 && !Met(Resident.Helena);
                case Scene.Radio: return Built(Antenna) && MissionWon(Special.Radio) && !Bit("cityTold", (int)scene);
                case Scene.House: return Built(House) && !Bit("cityTold", (int)scene);
                // Episódios: cada um espera o anterior.
                case Scene.HelenaCamp: return Met(Resident.Helena) && TripsTo(Trip.Hospital) > 0 && !Bit("cityTold", (int)scene);
                case Scene.MaxFamily: return Bit("cityTold", (int)Scene.HelenaCamp) && Met(Resident.Max) && TripsMade >= 3 && !Bit("cityTold", (int)scene);
                case Scene.SofiaRadio: return Bit("cityTold", (int)Scene.MaxFamily) && Met(Resident.Sofia) && Built(Antenna) && !Bit("cityTold", (int)scene);
                default: return false;
            }
        }

        /// <summary>A cena que se conta sozinha ao abrir o refúgio. Só uma por visita; as outras esperam na ficha da construção.</summary>
        public Scene NextScene
        {
            get
            {
                for (var s = Scene.Nando; s <= Scene.SofiaRadio; s++) if (s != Scene.House && SceneReady(s)) return s;
                return Scene.None;
            }
        }

        /// <summary>A cena que a ficha de uma construção oferece.</summary>
        public Scene SceneAt(int building)
        {
            for (var s = Scene.Nando; s <= Scene.SofiaRadio; s++) if (ScenePlace(s) == building && SceneReady(s)) return s;
            return Scene.None;
        }

        public static int ScenePlace(Scene s) => s == Scene.Nando || s == Scene.Ambulance ? Well
            : s == Scene.HelenaCamp ? Clinic : s == Scene.MaxFamily ? Tent
            : s == Scene.Radio || s == Scene.SofiaRadio ? Antenna : s == Scene.House ? House : Workplace[(int)Arriving(s)];

        public void See(Scene scene)
        {
            if (!SceneReady(scene)) return;
            if (scene == Scene.Nando || scene == Scene.Ambulance) SeeStory();
            else if (scene >= Scene.Radio) Mark("cityTold", (int)scene);
            else Mark("cityMet", (int)Arriving(scene));
        }

        /// <summary>A cena já foi vista e pode ser revista, sem prêmio nenhum.</summary>
        public bool SceneSeen(Scene scene) => scene == Scene.Nando ? Story > 0 : scene == Scene.Ambulance ? Story > 2
            : scene >= Scene.Radio ? Bit("cityTold", (int)scene) : scene >= Scene.Max && Met(Arriving(scene));

        // ---------------------------------------------------------------- casa, luzes e fonte

        /// <summary>Onde um especialista fica: 0 no trabalho, 1 na fogueira, 2 em casa, 3 na avenida.</summary>
        public const int Spots = 4;
        public int SpotOf(Resident r) => Built(House) ? store.Get("cityHome" + (int)r, 0) % Spots : 0;
        public void MoveNext(Resident r) { if (Built(House) && Met(r)) store.Set("cityHome" + (int)r, (SpotOf(r) + 1) % Spots); }

        /// <summary>Varal de luzes do Gerador: 0 nunca ligado, 1 claras, 2 coloridas, 3 apagado.</summary>
        public int Lights => Built(Generator) ? store.Get("cityLights", 0) : 0;
        public void SwitchLights() { if (Built(Generator)) store.Set("cityLights", Lights % 3 + 1); }

        /// <summary>A festa da cidade completa libera a estátua da buzina na praça.</summary>
        public bool Celebrated => Built(Fountain) && store.Get("cityParty", 0) == 1;
        public void Celebrate() { if (Built(Fountain)) store.Set("cityParty", 1); }

        // ---------------------------------------------------------------- avisos

        /// <summary>Há uma missão, uma cena ou uma primeira vez nesta construção.</summary>
        public bool HasOffer(int building)
        {
            if (!Built(building)) return false;
            if (SceneAt(building) != Scene.None) return true;
            for (var s = Special.Ambulance; s <= Special.TrainMax; s++)
                if (!IsCall(s) && MissionPlace[(int)s] == building && MissionOpen(s) && !MissionWon(s)) return true;
            for (var u = Upgrade.Garden; u <= Upgrade.Workshop; u++) if (UpgradePlace[(int)u] == building && CanUpgrade(u)) return true;
            return building == Tower && TripsMade == 0 && !TripOut || building == Garden && Meals == 0 && CanCook || building == Generator && Lights == 0 || building == Fountain && !Celebrated;
        }

        /// <summary>A oferta ainda não foi lida. Cada tipo de oferta marca uma vez: uma cena nova volta a avisar.</summary>
        public bool Unread(int building) => HasOffer(building) && store.Get("cityRead" + building, 0) != OfferCode(building);
        public void Read(int building) { if (HasOffer(building)) store.Set("cityRead" + building, OfferCode(building)); }
        int OfferCode(int building)
        {
            int code = 2 + (int)SceneAt(building);
            for (var u = Upgrade.Garden; u <= Upgrade.Workshop; u++) if (UpgradePlace[(int)u] == building && CanUpgrade(u)) code += 100 * (1 + UpgradeLevel(u));
            return code;
        }

        /// <summary>A reserva é uma só, então o aviso aparece só na Fogueira.</summary>
        public bool DeliveryAt(int building) => building == Barricade ? CanTakeShield : building == Tower ? TripBack : building == Campfire && Built(Campfire) && Stock > 0;

        /// <summary>O ponto do botão Refúgio no menu: há algo para ver, ler ou coletar.</summary>
        public bool RefugeNews
        {
            get
            {
                if (SeenBuildings < BuiltCount || Deliveries > 0 || TripBack || NextScene != Scene.None) return true;
                for (int i = 0; i < Buildings.Length; i++) if (Unread(i)) return true;
                return false;
            }
        }

        /// <summary>Pessoas que faltam para o próximo reforço, com a cidade completa.</summary>
        public int ToNextSupply => SupplyEvery - (Rescued - Buildings[Buildings.Length - 1]) % SupplyEvery;
    }
}
