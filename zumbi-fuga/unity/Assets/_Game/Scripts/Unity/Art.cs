using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>Visual provisório gerado por código, sem arquivos de imagem.</summary>
    static class Art
    {
        public static readonly Color[] Colors =
        {
            new Color(0.90f, 0.25f, 0.22f), new Color(0.20f, 0.55f, 0.95f), new Color(0.25f, 0.75f, 0.35f),
            new Color(0.95f, 0.75f, 0.15f), new Color(0.65f, 0.35f, 0.85f), new Color(0.95f, 0.50f, 0.15f)
        };
        public static readonly string[] Symbols = { "●", "■", "★", "◆", "✚", "♣" }; // para daltônicos

        const float Radius = 22;

        static void Draw(Rect rect, Color color, float radius) =>
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0,
                GUI.color * color, 0, radius);

        public static void Panel(Rect rect, Color color) =>
            Draw(rect, color, Mathf.Min(Radius, rect.width / 2, rect.height / 2));

        public static void Dot(Rect rect, Color color) => Draw(rect, color, Mathf.Min(rect.width, rect.height) / 2);

        public static void Padlock(Rect r)
        {
            var metal = new Color(0.85f, 0.87f, 0.9f);
            Dot(r, new Color(0.12f, 0.12f, 0.14f));
            Dot(new Rect(r.x + 17, r.y + 8, 26, 28), metal);
            Dot(new Rect(r.x + 23, r.y + 14, 14, 18), new Color(0.12f, 0.12f, 0.14f));
            Panel(new Rect(r.x + 13, r.y + 27, 34, 24), metal);
        }

        public static void Key(Rect r)
        {
            var gold = new Color(1f, 0.82f, 0.2f);
            var back = new Color(0.3f, 0.22f, 0.02f);
            Dot(r, back);
            Dot(new Rect(r.x + 7, r.y + 18, 24, 24), gold);
            Dot(new Rect(r.x + 14, r.y + 25, 10, 10), back);
            Panel(new Rect(r.x + 28, r.y + 27, 25, 7), gold);
            Panel(new Rect(r.x + 44, r.y + 31, 7, 13), gold);
        }
    }
}
