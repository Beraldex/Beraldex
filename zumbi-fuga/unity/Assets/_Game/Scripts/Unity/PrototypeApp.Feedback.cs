using System;
using UnityEngine;

namespace FugaLotada.Game
{
    // A opinião de quem joga: uma caixa de texto no menu, o envio e o agradecimento.
    public sealed partial class PrototypeApp
    {
        const int OpinionLimit = 1500;

        string opinion = "";
        bool opinionSending, opinionFailed;
        Opiniao opinionBox;

        void StartOpinion() => StartCoroutine(Opiniao.Find(box => opinionBox = box));

        /// <summary>Só aparece quando há para onde mandar.</summary>
        void DrawOpinionButton(Rect r)
        {
            if (opinionBox == null || !Button(r, T("feedback"))) return;
            opinion = PlayerPrefs.GetString("opinion", "");
            opinionSending = opinionFailed = false;
            info = Info.Opinion;
            if (Opiniao.OwnBox) opinionBox.Open(T);
        }

        void CloseOpinion()
        {
            if (opinionSending) return;
            KeepOpinion();
            if (Opiniao.OwnBox) opinionBox.Close();
            info = Info.None;
        }

        void KeepOpinion()
        {
            PlayerPrefs.SetString("opinion", opinion);
            PlayerPrefs.Save();
        }

        /// <summary>O agradecimento só aparece quando o envio saiu; se falhar, o texto continua na caixa.</summary>
        void OpinionDone(bool sent)
        {
            opinionSending = false;
            opinionFailed = !sent;
            if (sent) opinion = "";
            KeepOpinion();
            if (sent) info = Info.Thanks;
        }

        void DrawOpinion()
        {
            Shade(.75f);
            if (Opiniao.OwnBox)
            {
                // No navegador a caixa é da página: é ela que abre o teclado do celular.
                if (Event.current.type != EventType.Repaint) return;
                int end = opinionBox.State();
                if (end == Opiniao.Sent) OpinionDone(true);
                else if (end == Opiniao.Closed) info = Info.None;
                return;
            }
            var box = new Rect(50, height * .08f, Width - 100, 960);
            GUI.Box(box, GUIContent.none, panel);
            Text(new Rect(box.x, box.y + 25, box.width, 100), T("feedback"), title);
            Text(new Rect(box.x + 50, box.y + 125, box.width - 100, 110), T("feedback_ask"), small, Soft);
            var area = new Rect(box.x + 40, box.y + 250, box.width - 80, 400);
            Slab(area, new Color(.02f, .03f, .04f, 1));
            bool old = GUI.enabled;
            GUI.enabled = old && !opinionSending;
            GUI.SetNextControlName("opiniao");
            opinion = GUI.TextArea(new Rect(area.x + 20, area.y + 15, area.width - 40, area.height - 30), opinion, OpinionLimit,
                new GUIStyle(small) { alignment = TextAnchor.UpperLeft, clipping = TextClipping.Clip });
            if (opinion.Length == 0 && !opinionSending) GUI.FocusControl("opiniao");
            Text(new Rect(box.x + 40, box.y + 665, box.width - 80, 100), T(opinionSending ? "feedback_sending" : opinionFailed ? "feedback_failed" : "feedback_info"), tiny,
                opinionFailed && !opinionSending ? new Color(1, .7f, .4f) : Soft);
            if (Button(new Rect(box.x + 40, box.yMax - 170, 380, 130), T("cancel"))) CloseOpinion();
            GUI.enabled = old && !opinionSending && opinion.Trim().Length > 0;
            if (Button(new Rect(box.x + 440, box.yMax - 170, box.width - 480, 130), T("feedback_send"), action))
            {
                opinionSending = true;
                KeepOpinion();
                StartCoroutine(opinionBox.Send(opinion.Trim(), OpinionDone));
            }
            GUI.enabled = old;
        }

        void DrawThanks()
        {
            Shade(.75f);
            var box = new Rect(80, height / 2 - 330, Width - 160, 660);
            GUI.Box(box, GUIContent.none, panel);
            Icon(Around(new Vector2(Width / 2, box.y + 120), 150), "estrela");
            Text(new Rect(box.x, box.y + 205, box.width, 110), T("thanks"), title, Orange);
            Text(new Rect(box.x + 60, box.y + 315, box.width - 120, 150), T("thanks_info"), label);
            if (Button(new Rect(Width / 2 - 210, box.yMax - 165, 420, 120), T("ok"), action)) info = Info.None;
        }
    }
}
