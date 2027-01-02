using System;

namespace FugaLotada.Core
{
    /// <summary>Ajustes de dificuldade que podem mudar sem mexer nas regras nem na tabela gerada.</summary>
    public static class Balance
    {
        /// <summary>Barulhos a mais que a horda aguenta, por fase. A meta de 3 estrelas não muda.</summary>
        static readonly (int level, int extra)[] HordeSlack = { (10, 1) };

        /// <summary>
        /// Fases que oferecem uma vaga de graça depois de duas derrotas seguidas, só para a próxima tentativa.
        /// Nas de MercyLate a vaga deixa a fase quase automática, então a dica vem antes e a vaga só na derrota seguinte.
        /// </summary>
        public static readonly int[] MercyLevels = { 40, 70 }, MercyLate = { 80, 100 };
        public const int MercyAfter = 2, MercySlots = 1;

        /// <summary>Fases que oferecem a dica guiada, que aponta até GuideTips jogadas numa tentativa. Medido em ferramentas -- dicas.</summary>
        public static readonly int[] GuideLevels = { 60, 80, 90, 100 };
        public const int GuideTips = 3;

        /// <summary>Os avisos de poucas vagas aparecem a partir desta fase.</summary>
        public const int HintsFrom = 4;

        public static int HordeExtra(int level)
        {
            foreach (var s in HordeSlack) if (s.level == level) return s.extra;
            return 0;
        }

        public static bool OffersMercy(int level, int losses) => losses >= MercyAfter && Array.IndexOf(MercyLevels, level) >= 0
            || losses > MercyAfter && Array.IndexOf(MercyLate, level) >= 0;

        /// <summary>Oferece a dica guiada de graça. Nunca junto com a vaga.</summary>
        public static bool OffersGuide(int level, int losses) => losses >= MercyAfter && Array.IndexOf(GuideLevels, level) >= 0 && !OffersMercy(level, losses);
    }
}
