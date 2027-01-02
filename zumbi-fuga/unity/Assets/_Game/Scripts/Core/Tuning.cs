namespace FugaLotada.Core
{
    public readonly struct Tune
    {
        /// <summary>Facilidade: menos carros e menos espera nas vagas.</summary>
        public readonly int Ease;
        public readonly int ExtraMargin;
        public readonly int Seed;
        public Tune(int ease, int extraMargin, int seed) { Ease = ease; ExtraMargin = extraMargin; Seed = seed; }
    }

    /// <summary>Ajuste de cada fase. Gerado por ferramentas/Calibrar; não edite à mão.</summary>
    public static partial class Tuning
    {
        /// <summary>
        /// Como eram as fases trocadas depois de publicadas. Partidas, desafios e resgates guardados com o tabuleiro
        /// antigo continuam valendo: a impressão digital diz qual dos dois montar.
        /// </summary>
        public static bool TryOld(int number, out Tune tune)
        {
            for (int i = 0; i < Old.Length; i += 4)
                if (Old[i] == number) { tune = new Tune(Old[i + 1], Old[i + 2], Old[i + 3]); return true; }
            tune = default;
            return false;
        }

        public static Tune For(int number)
        {
            int i = (number - 1) * 3;
            return i + 2 < Table.Length ? new Tune(Table[i], Table[i + 1], Table[i + 2]) : new Tune(0, 0, 0);
        }
    }
}
