using System;

namespace FugaLotada.Core
{
    /// <summary>Ajustes de dificuldade que podem mudar sem mexer nas regras nem na tabela gerada.</summary>
    public static class Balance
    {
        /// <summary>Barulhos a mais que a horda aguenta, por fase. A meta de 3 estrelas não muda.</summary>
        static readonly (int level, int extra)[] HordeSlack = { (10, 1) };

        /// <summary>Fases que oferecem uma vaga de graça depois de tantas derrotas seguidas, só para a próxima tentativa.</summary>
        public static readonly int[] MercyLevels = { 40 };
        public const int MercyAfter = 2, MercySlots = 1;

        /// <summary>Os avisos de poucas vagas aparecem a partir desta fase.</summary>
        public const int HintsFrom = 4;

        public static int HordeExtra(int level)
        {
            foreach (var s in HordeSlack) if (s.level == level) return s.extra;
            return 0;
        }

        public static bool OffersMercy(int level, int losses) => losses >= MercyAfter && Array.IndexOf(MercyLevels, level) >= 0;
    }
}
