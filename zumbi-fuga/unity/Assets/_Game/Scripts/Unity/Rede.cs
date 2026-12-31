using System;
using System.Collections;
using System.Runtime.InteropServices;
using System.Text;
using FugaLotada.Online;
using UnityEngine;
using UnityEngine.Networking;

namespace FugaLotada.Game
{
    /// <summary>Leva os pedidos ao servidor sem parar o jogo.</summary>
    sealed class WebTransport : ITransport
    {
        readonly MonoBehaviour owner;
        readonly string server;
        public WebTransport(MonoBehaviour owner, string server) { this.owner = owner; this.server = server; }

        public void Send(string method, string path, string token, string body, Action<int, string> done) => owner.StartCoroutine(Go(method, path, token, body, done));

        IEnumerator Go(string method, string path, string token, string body, Action<int, string> done)
        {
            using var r = new UnityWebRequest(server + path, method) { downloadHandler = new DownloadHandlerBuffer(), timeout = 12 };
            if (body != null)
            {
                r.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                r.SetRequestHeader("Content-Type", "application/json");
            }
            if (!string.IsNullOrEmpty(token)) r.SetRequestHeader("Authorization", "Bearer " + token);
            yield return r.SendWebRequest();
            bool answered = r.result == UnityWebRequest.Result.Success || r.result == UnityWebRequest.Result.ProtocolError;
            done(answered ? (int)r.responseCode : 0, answered ? r.downloadHandler.text : null);
        }

        /// <summary>
        /// O endereço do servidor vem de StreamingAssets/online.txt ("." é o próprio site) ou de -servidor.
        /// Vazio desliga a parte online. Sem criptografia, só vale o próprio aparelho.
        /// </summary>
        public static IEnumerator FindServer(Action<string> found)
        {
            string address = Argument("servidor");
            if (address == null)
            {
                yield return ReadFile("online.txt", text => address = text);
            }
            if (address == "." && Uri.TryCreate(Application.absoluteURL, UriKind.Absolute, out var page)) address = page.GetLeftPart(UriPartial.Authority);
            if (Uri.TryCreate(address, UriKind.Absolute, out var uri) && (uri.Scheme == "https" || (uri.Scheme == "http" && uri.IsLoopback))) found(address.TrimEnd('/'));
        }

        /// <summary>Um arquivo de StreamingAssets; vazio se não existe.</summary>
        public static IEnumerator ReadFile(string name, Action<string> done)
        {
            string path = Application.streamingAssetsPath + "/" + name;
            if (!path.Contains("://")) path = new Uri(path).AbsoluteUri;
            using var r = UnityWebRequest.Get(path);
            r.timeout = 8;
            yield return r.SendWebRequest();
            done(r.result == UnityWebRequest.Result.Success ? r.downloadHandler.text.Trim() : "");
        }

        public static string Argument(string name)
        {
#if UNITY_STANDALONE || UNITY_EDITOR
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-" + name);
            if (i >= 0 && i + 1 < args.Length) return args[i + 1];
#endif
            return null;
        }
    }

    /// <summary>Compartilhar, copiar e digitar em cada plataforma. Nada sai sem o jogador escolher.</summary>
    static class Partilha
    {
        public enum State { Waiting, Opened, Copied, Cancelled, Failed }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void HonkShare(string text);
        [DllImport("__Internal")] static extern void HonkCopy(string text);
        [DllImport("__Internal")] static extern int HonkShareState();
        [DllImport("__Internal")] static extern string HonkAsk(string title, string value);

        /// <summary>No navegador, digitar usa a caixa do próprio navegador, que abre o teclado do celular.</summary>
        public const bool Asks = true;
        public static string Ask(string title, string value) => HonkAsk(title, value);
        public static State Now => (State)HonkShareState();
        public static void Share(string text) => HonkShare(text);
        public static void Copy(string text) => HonkCopy(text);
#else
        public const bool Asks = false;
        public static string Ask(string title, string value) => value;
        static State state;
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void HonkShare(string text);
        [DllImport("__Internal")] static extern int HonkShareState();
        static bool sheet;
        public static State Now => sheet ? (State)HonkShareState() : state;
        public static void Share(string text) { sheet = true; HonkShare(text); }
        public static void Copy(string text) { sheet = false; Clip(text); }
#else
        public static State Now => state;

        public static void Share(string text)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var intentClass = new AndroidJavaClass("android.content.Intent");
                using var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND");
                intent.Call<AndroidJavaObject>("setType", "text/plain").Dispose();
                intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.TEXT", text).Dispose();
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intent, null);
                activity.Call("startActivity", chooser);
                state = State.Opened; // o Android não conta se a mensagem foi enviada
            }
            catch (AndroidJavaException) { Clip(text); }
#else
            Clip(text);
#endif
        }

        public static void Copy(string text) => Clip(text);
#endif
        static void Clip(string text)
        {
            GUIUtility.systemCopyBuffer = text;
            state = GUIUtility.systemCopyBuffer == text ? State.Copied : State.Failed;
        }
#endif
    }
}
