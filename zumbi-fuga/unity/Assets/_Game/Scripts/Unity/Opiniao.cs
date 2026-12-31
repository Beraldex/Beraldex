using System;
using System.Collections;
using System.Runtime.InteropServices;
using FugaLotada.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace FugaLotada.Game
{
    /// <summary>
    /// Leva a opinião até um formulário do Google. StreamingAssets/feedback.txt guarda o endereço de envio e o campo:
    /// https://docs.google.com/forms/d/e/CODIGO/formResponse entry.NUMERO. Vazio esconde o botão.
    /// </summary>
    sealed class Opiniao
    {
        public const int Sent = 1, Closed = 2;

        readonly string address, field;
        Opiniao(string address, string field) { this.address = address; this.field = field; }

        public static IEnumerator Find(Action<Opiniao> found)
        {
            string text = WebTransport.Argument("feedback");
            if (text == null) yield return WebTransport.ReadFile("feedback.txt", t => text = t);
            var parts = (text ?? "").Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2 || !Uri.TryCreate(parts[0], UriKind.Absolute, out var uri)) yield break;
            if (uri.Scheme == "https" || (uri.Scheme == "http" && uri.IsLoopback)) found(new Opiniao(parts[0], parts[1]));
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void HonkForm(string texts, string address, string field, int limit);
        [DllImport("__Internal")] static extern int HonkFormState();
        [DllImport("__Internal")] static extern void HonkFormClose();

        public const bool OwnBox = true;

        public void Open(Func<string, object[], string> t)
        {
            string W(string key) => t(key, Array.Empty<object>());
            // Sem isto o jogo pega as teclas antes da caixa de texto.
            WebGLInput.captureAllKeyboardInput = false;
            HonkForm(Online.Json.Write("title", W("feedback"), "ask", W("feedback_ask"), "info", W("feedback_info"), "send", W("feedback_send"),
                "cancel", W("cancel"), "sending", W("feedback_sending"), "failed", W("feedback_failed")), address, field, 1500);
        }

        public int State()
        {
            int s = HonkFormState();
            if (s != 0) WebGLInput.captureAllKeyboardInput = true;
            return s;
        }

        public void Close() { HonkFormClose(); WebGLInput.captureAllKeyboardInput = true; }
#else
        public const bool OwnBox = false;
        public void Open(Func<string, object[], string> t) { }
        public int State() => 0;
        public void Close() { }
#endif

        /// <summary>Fora do navegador dá para ler a resposta: só conta como enviado se o formulário aceitou.</summary>
        public IEnumerator Send(string text, Action<bool> done)
        {
            var form = new WWWForm();
            form.AddField(field, text);
            using var r = UnityWebRequest.Post(address, form);
            r.timeout = 20;
            yield return r.SendWebRequest();
            // Um formulário fechado ou que exige login responde com outra página.
            done(r.result == UnityWebRequest.Result.Success && r.responseCode == 200 && r.url.Contains("formResponse"));
        }
    }
}
