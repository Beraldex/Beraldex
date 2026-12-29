using System.Collections.Generic;

namespace FugaLotada.Core
{
    public enum Language { En, PtBr, Es }

    /// <summary>Tabela de textos do protótipo (ordem: inglês, português, espanhol).</summary>
    public static class Texts
    {
        static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
        {
            { "level",     new[] { "Level {0}", "Fase {0}", "Nivel {0}" } },
            { "horde",     new[] { "Horde {0}/{1}", "Horda {0}/{1}", "Horda {0}/{1}" } },
            { "no_horde",  new[] { "No horde yet", "Ainda sem horda", "Aún sin horda" } },
            { "queue",     new[] { "Survivors left: {0}", "Sobreviventes: {0}", "Supervivientes: {0}" } },
            { "tap_hint",  new[] { "Tap a car with a clear way out", "Toque num carro com saída livre", "Toca un auto con la salida libre" } },
            { "blocked",   new[] { "Honk! The noise draws zombies", "Bi-bi! O barulho atrai zumbis", "¡Piii! El ruido atrae zombis" } },
            { "no_slot",   new[] { "No free spot", "Não há vaga livre", "No hay lugar libre" } },
            { "undo",      new[] { "Undo", "Desfazer", "Deshacer" } },
            { "extra",     new[] { "Extra spot", "Vaga extra", "Lugar extra" } },
            { "restart",   new[] { "Restart", "Reiniciar", "Reiniciar" } },
            { "next",      new[] { "Next level", "Próxima fase", "Siguiente nivel" } },
            { "won",       new[] { "Everyone escaped!", "Todos escaparam!", "¡Todos escaparon!" } },
            { "lost_jam",  new[] { "The parking spots jammed", "As vagas travaram", "Los lugares se atascaron" } },
            { "lost_horde",new[] { "The horde arrived!", "A horda chegou!", "¡Llegó la horda!" } },
        };

        public static IEnumerable<string> Keys => Table.Keys;

        public static string Get(Language language, string key, params object[] args)
        {
            var text = Table[key][(int)language];
            return args.Length == 0 ? text : string.Format(text, args);
        }
    }
}
