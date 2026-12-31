using System.Runtime.InteropServices;
using FugaLotada.Core;
using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>
    /// Erros e uso, para corrigir o jogo. Só a versão do navegador envia, e só se o jogador deixar.
    /// O envio está na página (WebGLTemplates/Honk/index.html); o destino, em StreamingAssets/dados.txt.
    /// </summary>
    static class Dados
    {
        public const int Unset = 0, On = 1, Off = 2;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int HonkDataState();
        [DllImport("__Internal")] static extern void HonkDataChoose(int yes);
        [DllImport("__Internal")] static extern void HonkDataEvent(string text);
        [DllImport("__Internal")] static extern void HonkDataError(string text);

        /// <summary>-1 se não há para onde enviar.</summary>
        public static int State => HonkDataState();
        public static void Choose(bool yes) => HonkDataChoose(yes ? 1 : 0);
        public static void Event(string text) => HonkDataEvent(text);

        public static void Watch() => Application.logMessageReceived += (text, stack, type) =>
        {
            if (type == LogType.Exception || type == LogType.Assert || type == LogType.Error) HonkDataError(text + "\n" + stack);
        };
#else
        public static int State => -1;
        public static void Choose(bool yes) { }
        public static void Event(string text) { }
        public static void Watch() { }
#endif
    }

    public sealed partial class PrototypeApp
    {
        bool dataAsked;
        float playedFrom;

        string DataLevel => mode == Mode.Campaign ? levelNumber.ToString() : mode.ToString().ToLowerInvariant();
        string DataTime => Mathf.RoundToInt(Time.unscaledTime - playedFrom) + "s";
        /// <summary>Em que ponto a partida estava: no meio, perdida ou vencida.</summary>
        string DataPoint => game.Status == GameStatus.Playing ? "meio" : game.Status == GameStatus.Won ? "vitoria" : "derrota";

        void DataEnd() => Dados.Event(game.Status == GameStatus.Won
            ? $"venceu:{DataLevel}:{game.Stars}estrelas:{DataTime}:{game.Helps}ajudas"
            : $"perdeu:{DataLevel}:{(game.Status == GameStatus.LostJam ? "vagas" : "horda")}:{DataTime}:{game.Moves.Count}toques");

        void DrawDataButton(Rect r)
        {
            int state = Dados.State;
            if (state < 0) return;
            if (state == Dados.Unset && !dataAsked && info == Info.None) info = Info.Data;
            if (Button(r, T(state == Dados.On ? "data_on" : "data_off"))) info = Info.Data;
        }

        void DrawData()
        {
            dataAsked = true;
            Shade(.75f);
            var box = new Rect(60, height / 2 - 430, Width - 120, 860);
            GUI.Box(box, GUIContent.none, panel);
            Text(new Rect(box.x, box.y + 35, box.width, 110), T("data"), title);
            Text(new Rect(box.x + 60, box.y + 155, box.width - 120, 480), T("data_info"), small);
            bool yes = Button(new Rect(box.x + 420, box.yMax - 180, box.width - 460, 135), T("data_yes"), action);
            if (!yes && !Button(new Rect(box.x + 40, box.yMax - 180, 360, 135), T("data_no"))) return;
            Dados.Choose(yes);
            info = Info.None;
        }
    }
}
