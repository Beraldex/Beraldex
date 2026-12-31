#if HONK_DEMO
using FugaLotada.Core;
using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>
    /// Progressos prontos para experimentar o refúgio. Só existe na versão de teste (HONK_DEMO), que tem nome e progresso próprios:
    /// o jogo publicado nem contém este código. Uso: -perfil nome -demo inicio|meio|avancado|completo [-avancar horas] [-zerar].
    /// </summary>
    static class DemoProfiles
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Prepare()
        {
            string demo = WebTransport.Argument("demo");
            if (demo == null || WebTransport.Argument("perfil") == null || Application.productName != "Honk Refugio Teste") return;
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-zerar") >= 0) PlayerPrefs.DeleteAll();
            var store = new PrefsStore();
            // -avancar N: finge que se passaram N horas, para não esperar uma expedição de verdade.
            if (int.TryParse(WebTransport.Argument("avancar"), out int hours) && hours > 0) store.Set("demoAhead", store.Get("demoAhead", 0) + hours * 3600);
            if (store.Get("demo", 0) == 1) return;
            store.Set("demo", 1);
            if (demo == "meio") Fill(store, 730, 13, 0);
            else if (demo == "avancado") Fill(store, 4700, 46, 1); // a história da ambulância pela metade
            else if (demo == "completo") Fill(store, 9600, 88, 3);
            PlayerPrefs.Save();
        }

        static void Fill(IStore store, int rescued, int unlocked, int story)
        {
            store.Set("rescued", rescued);
            store.Set("unlocked", unlocked);
            store.Set("story", story);
            store.Set("coins", 200);
            for (int level = 1; level < unlocked; level++) store.Set("stars" + level, 1 + level % 3);
            store.Set("refugeSeen", new Progress(store).BuiltCount);
        }
    }
}
#endif
