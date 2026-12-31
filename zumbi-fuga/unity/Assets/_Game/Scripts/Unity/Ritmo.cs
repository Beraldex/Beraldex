using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace FugaLotada.Game
{
    /// <summary>
    /// No navegador, mede a fluidez de verdade e, se o aparelho não acompanha, desenha com menos detalhe.
    /// Só muda a imagem: regras, fases e pontos não dependem disto. No jogo instalado não faz nada.
    /// </summary>
    static class Ritmo
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        const int Lightest = 3;
        const float Window = 2.5f, Settle = 4, Stall = .25f;

        static Light sun;
        static float wait, time;
        static int level, frames, slow, stalls;

        [DllImport("__Internal")] static extern void HonkDensity(float most);

        public static void Start(Light light) { sun = light; wait = Settle; Apply(); }

        public static void Tick(float dt)
        {
            if (level >= Lightest) return;
            // Um quadro longo sozinho é carregar uma fase ou voltar de outra aba, não lentidão.
            if (dt <= Stall) stalls = 0;
            else if (++stalls < 4) return;
            if (wait > 0) { wait -= dt; return; }
            time += dt; frames++;
            if (time < Window) return;
            float fps = frames / time;
            time = 0; frames = 0;
            slow = TooSlow(fps) ? slow + 1 : 0;
            // Muito lento, não espera a segunda medida.
            if (slow < (fps < 20 ? 1 : 2)) return;
            slow = 0; level++; wait = 1;
            Apply();
            Dados.Event("leve" + level + ":" + Mathf.RoundToInt(fps));
        }

        /// <summary>Trinta quadros firmes são o modo de economia de bateria do iPhone: baixar o detalhe não ajudaria.</summary>
        static bool TooSlow(float fps) => fps < 45 && !(fps > 28.5f && fps < 31.5f);

        /// <summary>Do nível 0, o normal, ao 3, o mais leve.</summary>
        static void Apply()
        {
            sun.shadows = level >= 2 ? LightShadows.None : level == 1 ? LightShadows.Hard : LightShadows.Soft;
            sun.shadowCustomResolution = level == 1 ? 1024 : 2048;
            QualitySettings.antiAliasing = level >= 3 ? 0 : level >= 1 || Application.isMobilePlatform ? 2 : 4;
            HonkDensity(level == 0 ? 2 : level == 1 ? 1.5f : level == 2 ? 1.25f : 1);
        }
#else
        public static void Start(Light light) { }
        public static void Tick(float dt) { }
#endif
    }
}
