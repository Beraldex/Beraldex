namespace FugaLotada.Core
{
    /// <summary>Números do refúgio que podem mudar sem mexer nas regras. São valores iniciais de teste.</summary>
    public static class RefugeConfig
    {
        /// <summary>Barricada: uma proteção a cada tantas fases novas, uma entrega pendente por vez.</summary>
        public const int ShieldEvery = 8;
        /// <summary>Reserva que Fogueira, Poço e Enfermaria dividem: uma entrega a cada tantas fases novas, até o limite guardado.</summary>
        public const int StockEvery = 5, StockCap = 3, StockCoins = 20;
        /// <summary>Horta: alimentos por fase nova, quanto cabe e quanto o João acrescenta.</summary>
        public const int FoodPerWin = 1, FoodCap = 10, FoodCapJoao = 15;
        /// <summary>Refeição da comunidade.</summary>
        public const int MealCost = 3, MealCoins = 5, MealsPerDay = 2;
        /// <summary>O que um progresso antigo encontra na primeira visita, em vez de pagar pelo passado.</summary>
        public const int WelcomeStock = 1, WelcomeFood = 3;

        /// <summary>Prêmio único de cada missão, na ordem de Special: moedas e item (-1 = nenhum).</summary>
        public static readonly (int coins, int item)[] Prizes =
        {
            (Progress.StoryCoins, -1), (30, -1), (50, (int)Item.Barricade), (60, (int)Item.Flare), (40, (int)Item.Spray),
            (0, -1), (0, -1), (0, -1), (0, -1), (0, -1), (0, -1), (0, -1), (0, -1), (0, -1)
        };

        // ---------------------------------------------------------------- expedições, na ordem de Trip

        /// <summary>Aumente ao mudar o que uma expedição entrega.</summary>
        public const int TripVersion = 1;
        public static readonly int[] TripMinutes = { 15, 30, 60, 180, 360 };
        public static readonly int[] TripFood = { 0, 1, 2, 3, 4 };
        /// <summary>Nível da Torre que revela cada destino.</summary>
        public static readonly int[] TripTower = { 0, 0, 1, 2, 3 };
        /// <summary>Quem costuma ir. Se ainda não foi encontrado, vão voluntários.</summary>
        public static readonly Resident[] TripGuide = { Resident.Joao, Resident.Nando, Resident.Helena, Resident.Marcos, Resident.Sofia };
        /// <summary>A primeira expedição de todas é uma demonstração.</summary>
        public const int FirstTripSeconds = 45;
        public const int MarketFood = 2, MaxFood = 1, CopterParts = 3;
        /// <summary>Quanto cada nível da Oficina e um guia treinado encurtam a viagem.</summary>
        public const float WorkshopSpeed = .1f, TrainedSpeed = .2f;

        // ---------------------------------------------------------------- melhorias e rádio

        public const int UpgradeLevels = 3, GardenRoom = 3;
        public static readonly int[] UpgradeFood = { 2, 4, 6 };
        /// <summary>Pontos de expedição para a 1ª, 2ª, 3ª... melhoria. Cada expedição soma 1; a da Oficina soma 2. Não são gastos.</summary>
        public static readonly int[] UpgradeScore = { 1, 3, 5, 8, 11, 14, 18, 22, 26 };
        /// <summary>Alimentos por pedido de socorro atendido.</summary>
        public const int CallFood = 2;
    }
}
