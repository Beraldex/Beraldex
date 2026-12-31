using System;
using System.Linq;
using FugaLotada.Core;
using Xunit;

public class ExpeditionTests
{
    const long Start = 1_800_000_000;
    long now = Start;

    /// <summary>Um progresso com relógio controlado. trips: já passou da expedição de demonstração.</summary>
    (Memory store, Progress p) City(int rescued = 9000, int food = 10, bool trips = true, int story = 3)
    {
        var store = new Memory();
        store.Set("rescued", rescued);
        store.Set("unlocked", 60);
        store.Set("story", story);
        var p = Open(store);
        store.Set("refugeSeen", p.BuiltCount);
        p.PrepareRefuge();
        store.Set("cityFood", food);
        if (trips) { store.Set("tripId", 5); store.Set("tripScore", 5); }
        return (store, p);
    }
    Progress Open(IStore store) => new Progress(store) { Clock = () => now };

    [Fact]
    public void TheFirstTripIsAShortDemoAndTheTowerOpensTheMap()
    {
        var (_, none) = City(1799);
        Assert.False(none.TripsOpen || none.Send(Trip.Market));
        var (_, p) = City(1800, 0, false);
        Assert.True(p.HasOffer(Progress.Tower));
        Assert.InRange(p.PlanTrip(Trip.Market).Seconds, 1, 60);
        Assert.True(p.Send(Trip.Market)); // de graça, mesmo sem comida
        now += 60;
        Assert.True(p.TripBack && p.RefugeNews && p.DeliveryAt(Progress.Tower));
        Assert.Equal(RefugeConfig.MarketFood, p.Receive().Food);
        Assert.Equal(15 * 60, p.PlanTrip(Trip.Market).Seconds);
        Assert.False(p.TripSeen(Trip.Hospital));
    }

    [Fact]
    public void SendingChargesOnceAndNeedsFood()
    {
        var (_, p) = City(9000, 1);
        Assert.True(p.Send(Trip.Workshop));
        Assert.Equal(0, p.Food);
        Assert.False(p.Send(Trip.Workshop) || p.Send(Trip.Market)); // toque duplo
        Assert.Equal(0, p.Food);
        now += 3600;
        p.Receive();
        Assert.Equal(7, p.TripScore);
        var (_, poor) = City(9000, 0);
        Assert.False(poor.CanSend(Trip.Workshop) || poor.Send(Trip.Workshop));
        Assert.False(poor.TripOut);
        Assert.True(poor.CanSend(Trip.Market));
    }

    [Theory]
    [InlineData(14 * 60, false)] [InlineData(15 * 60, true)] [InlineData(6 * 3600, true)] [InlineData(24 * 3600, true)] [InlineData(7 * 86400, true)]
    public void ClosingTheGameKeepsOneTripAndPaysOnce(int away, bool back)
    {
        var (store, p) = City(9000, 0);
        p.Send(Trip.Market);
        int promised = p.CurrentTrip.Food;
        now += away;
        p = Open(store); // fechou e abriu
        Assert.Equal(back, p.TripBack);
        Assert.Equal(back ? promised : 0, p.Receive().Food);
        for (int i = 0; i < 100; i++) Assert.False(back && p.Receive().Any);
        Assert.Equal(back ? promised : 0, p.Food);
        Assert.Equal(!back, p.TripOut);
        Assert.Equal((9000, 12), (p.Rescued, p.BuiltCount)); // uma semana fora não custa nada
    }

    [Fact]
    public void AClockThatGoesBackKeepsTheTimeLeft()
    {
        var (_, p) = City();
        p.Send(Trip.Market);
        now += 300;
        Assert.Equal(600, p.TripLeft);
        now -= 5 * 86400;
        Assert.Equal(600, p.TripLeft);
        Assert.InRange(p.TripDone, .3f, .34f);
        now += 600;
        Assert.True(p.TripBack);
        now -= 86400; // já tinha voltado: continua de volta
        Assert.True(p.TripBack);
        Assert.True(p.Receive().Any);
        Assert.Equal(0, p.TripLeft);
    }

    [Fact]
    public void TheLimitedPrizeComesOnceADayAndIsPromisedBefore()
    {
        var (store, p) = City(9000, 40);
        store.Set("cityUp1", 3);
        for (int i = 0; i < 4; i++)
        {
            var plan = p.PlanTrip(Trip.Hospital);
            Assert.Equal(i == 0 || i == 3 ? Gain.Item : Gain.Food, plan.Gain);
            int items = Enum.GetValues(typeof(Item)).Cast<Item>().Sum(p.Items), food = p.Food;
            Assert.True(p.Send(Trip.Hospital));
            if (i == 1) { now -= 86400 * 2; Assert.Equal(plan.Seconds, p.TripLeft); } // atrasar o relógio não abre outro prêmio
            now += plan.Seconds;
            p.Receive();
            Assert.Equal(items + (plan.Gain == Gain.Item ? 1 : 0), Enum.GetValues(typeof(Item)).Cast<Item>().Sum(p.Items));
            if (plan.Gain == Gain.Food) Assert.True(p.Food > food);
            if (i == 2) now += 86400 * 4;
        }
    }

    [Fact]
    public void AFullStoreLosesNothing()
    {
        var (store, p) = City(9000, 10);
        store.Set("cityUp1", 3);
        store.Set("cityPost", 1);
        store.Set("cityStock", RefugeConfig.StockCap);
        p.Send(Trip.Base);
        now += 3 * 3600;
        Assert.Equal(1, p.Receive().Supplies);
        Assert.Equal(RefugeConfig.StockCap + 1, p.Stock);
        store.Set("cityFood", 10);
        p.Send(Trip.Market);
        now += 3600;
        p.Receive();
        Assert.Equal(12, p.Food);
        p.Win(60, 3, 1); // cheia: a Horta para, mas não joga fora
        Assert.Equal(12, p.Food);
    }

    [Fact]
    public void BaseAndAirportBuildSomethingVisible()
    {
        var (store, p) = City(9000, 60);
        store.Set("cityUp1", 3);
        Assert.Equal(Gain.Post, p.PlanTrip(Trip.Base).Gain);
        p.Send(Trip.Base); now += 86400; p.Receive();
        Assert.True(p.GuardPost);
        Assert.Equal(Gain.Supply, p.PlanTrip(Trip.Base).Gain);
        for (int i = 0; i < 3; i++) { Assert.False(p.Copter); Assert.Equal(Gain.Copter, p.PlanTrip(Trip.Airport).Gain); p.Send(Trip.Airport); now += 86400; p.Receive(); }
        Assert.True(p.Copter);
        Assert.Equal(Gain.Item, p.PlanTrip(Trip.Airport).Gain);
    }

    [Fact]
    public void UpgradesCostFoodOnceAndChangeTheRefuge()
    {
        var (store, p) = City(9000, 100);
        int cap = p.FoodCap;
        Assert.True(p.Improve(Upgrade.Garden, 0));
        Assert.False(p.Improve(Upgrade.Garden, 0)); // toque repetido
        Assert.Equal((98, cap + RefugeConfig.GardenRoom), (p.Food, p.FoodCap));
        Assert.False(p.TripSeen(Trip.Hospital));
        Assert.True(p.Improve(Upgrade.Tower, 0));
        Assert.True(p.TripSeen(Trip.Hospital));
        int before = p.PlanTrip(Trip.Hospital).Seconds;
        Assert.True(p.Improve(Upgrade.Workshop, 0));
        Assert.True(p.PlanTrip(Trip.Hospital).Seconds < before);
        Assert.Equal(3, p.UpgradeWait); // três feitas com 5 pontos: a quarta pede 8
        Assert.False(p.Improve(Upgrade.Garden, 1));
        store.Set("tripScore", 99);
        for (int i = 0; i < 20; i++) for (var u = Upgrade.Garden; u <= Upgrade.Workshop; u++) p.Improve(u, p.UpgradeLevel(u));
        Assert.True(p.UpgradeFull(Upgrade.Garden) && p.UpgradeFull(Upgrade.Tower) && p.UpgradeFull(Upgrade.Workshop));
        Assert.Equal(100 - 3 * 12, p.Food);
        var (_, young) = City(3499, 50);
        Assert.False(young.Improve(Upgrade.Tower, 0));
    }

    [Fact]
    public void EachResidentTrainsOnceAndMaxHelps()
    {
        var (_, p) = City(9000, 50, true, 1);
        Assert.False(p.WinMission(Special.TrainMax).Any);
        p.WinMission(Special.Training);
        Assert.False(p.MissionOpen(Special.TrainMax)); // ainda não foi encontrado
        int food = p.PlanTrip(Trip.Market).Food;
        p.WinMission(Special.Max); p.See(Scene.Max);
        Assert.Equal(food + 1, p.PlanTrip(Trip.Market).Food);
        p.WinMission(Special.TrainMax);
        Assert.True(p.Trained(Resident.Max));
        Assert.Equal(food + 2, p.PlanTrip(Trip.Market).Food);
        int time = p.PlanTrip(Trip.Workshop).Seconds, coins = p.Coins;
        p.WinMission(Special.TrainNando);
        Assert.True(p.PlanTrip(Trip.Workshop).Seconds < time);
        Assert.Equal(coins, p.Coins);
        Assert.True(p.Send(Trip.Workshop));
        Assert.True(p.Away(Resident.Nando) && p.Met(Resident.Nando)); // fora, mas nada dele fecha
        Assert.True(p.MissionOpen(Special.Ambulance));
    }

    [Fact]
    public void RadioCallsTakeTurns()
    {
        var (_, p) = City(9000, 0);
        Assert.False(p.WinMission(Special.CallHospital).Any);
        p.WinMission(Special.Radio);
        for (int round = 0; round < 2; round++)
            for (var s = Special.CallHospital; s <= Special.CallNight; s++)
            {
                Assert.Equal(s, p.CallNow);
                Assert.True(p.WinMission(s).Food >= RefugeConfig.CallFood);
                int food = p.Food;
                Assert.False(p.WinMission(s).Any); // repetir o mesmo não paga
                Assert.Equal(food, p.Food);
            }
        p.NextCall();
        Assert.Equal((Special.CallRoad, 6), (p.CallNow, p.CallsAnswered));
    }

    [Fact]
    public void EpisodesComeInOrderAndCanBeSeenAgain()
    {
        var (store, p) = City(9000, 50);
        p.WinMission(Special.Max); p.SwitchLights();
        while (p.NextScene != Scene.None) p.See(p.NextScene);
        Assert.False(p.SceneReady(Scene.HelenaCamp) || p.SceneReady(Scene.MaxFamily) || p.SceneReady(Scene.SofiaRadio));
        store.Set("cityUp1", 1);
        p.Send(Trip.Hospital); now += 86400; p.Receive();
        Assert.Equal(Scene.HelenaCamp, p.NextScene);
        Assert.False(p.SceneReady(Scene.MaxFamily));
        p.See(Scene.MaxFamily); // fora de ordem não vale
        Assert.False(p.SceneSeen(Scene.MaxFamily));
        p.See(Scene.HelenaCamp);
        Assert.Equal(Scene.MaxFamily, p.NextScene);
        p.See(Scene.MaxFamily);
        Assert.Equal(Scene.SofiaRadio, p.SceneAt(Progress.Antenna));
        string before = SaveData.Export(store);
        p.See(Scene.HelenaCamp); p.See(Scene.Helena);
        Assert.Equal(before, SaveData.Export(store));
        Assert.True(p.SceneSeen(Scene.HelenaCamp) && p.SceneSeen(Scene.Ambulance) && !p.SceneSeen(Scene.SofiaRadio));
    }

    [Fact]
    public void MealsPayTwiceADay()
    {
        var (_, p) = City(1200, 30);
        Assert.Equal((5, 5, 0, 4), (p.Cook(), p.Cook(), p.Cook(), p.Meals + 1));
        now += 86400;
        Assert.Equal(5, p.Cook());
        now -= 86400;
        Assert.Equal((5, 0), (p.Cook(), p.Cook()));
    }

    [Fact]
    public void ATripSurvivesTheMoveToAnotherDevice()
    {
        var (a, p) = City(9000, 20);
        p.Send(Trip.Workshop);
        string text = SaveData.Export(a);
        var b = new Memory();
        b.Set("tripTo", 5); b.Set("cityUp0", 3); // outro perfil: nada dele pode sobrar
        Assert.True(SaveData.Import(b, text));
        Assert.Equal(text, SaveData.Export(b));
        now += 1800;
        var q = Open(b);
        Assert.Equal(0, q.UpgradeLevel(Upgrade.Garden));
        Assert.True(q.TripBack);
        q.Receive();
        Assert.Equal(7, q.TripScore);
        // Progresso da etapa 1, sem nenhum campo de expedição.
        Assert.True(SaveData.Import(b, "honk1;v=2;rescued=2000;unlocked=30;cityV=1;cityFood=4"));
        Assert.False(q.TripOut);
        Assert.Equal((4, 0, 0), (q.Food, q.TripsMade, q.TripScore));
        Assert.True(q.Send(Trip.Market));
    }

    [Fact]
    public void AFinishedCityStillHasThingsToDo()
    {
        var (store, p) = City(12000, 20);
        store.Set("unlocked", 1000); store.Set("cityParty", 1);
        Assert.True(p.Send(Trip.Market) && p.CallsOpen == false);
        p.WinMission(Special.Radio);
        for (int day = 0; day < 30; day++) { now += 86400; Assert.True(p.TripBack); p.Receive(); Assert.True(p.WinMission(p.CallNow).Any); Assert.True(p.Send(Trip.Market)); }
    }
}

public class PluralTests
{
    [Theory]
    [InlineData(Language.PtBr, "trip_cost", 1, "custa 1 alimento")] [InlineData(Language.PtBr, "trip_cost", 2, "custa 2 alimentos")]
    [InlineData(Language.Es, "c_shield_left", 1, "La próxima llega en 1 nivel nuevo.")] [InlineData(Language.Es, "c_shield_left", 11, "La próxima llega en 11 niveles nuevos.")]
    [InlineData(Language.En, "zombie", 1, "A zombie holds it. Move 1 more car")]
    public void TheNumberDecidesThePlural(Language language, string key, int n, string expected) => Assert.Equal(expected, Texts.Get(language, key, n));
}
