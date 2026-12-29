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

        static Texture2D rounded, circle;

        static Texture2D Make(int size, float radius)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(radius - x, x - (size - 1 - radius), 0);
                    float dy = Mathf.Max(radius - y, y - (size - 1 - radius), 0);
                    float alpha = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                    texture.SetPixel(x, y, new Color(1, 1, 1, alpha));
                }
            texture.Apply();
            return texture;
        }

        static void Draw(Rect rect, Texture2D texture, Color color)
        {
            var previous = GUI.color;
            GUI.color = previous * color;
            GUI.DrawTexture(rect, texture);
            GUI.color = previous;
        }

        public static void Panel(Rect rect, Color color)
        {
            if (rounded == null) rounded = Make(64, 14);
            Draw(rect, rounded, color);
        }

        public static void Dot(Rect rect, Color color)
        {
            if (circle == null) circle = Make(64, 31.5f);
            Draw(rect, circle, color);
        }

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

        /// <summary>Carro visto de cima; direction segue a ordem cima, direita, baixo, esquerda.</summary>
        public static void Car(Rect r, Color color, int direction)
        {
            var dark = Color.Lerp(color, Color.black, 0.45f);
            Panel(r, dark);
            Panel(new Rect(r.x + 5, r.y + 5, r.width - 10, r.height - 10), color);

            var glass = new Color(0.75f, 0.9f, 1f, 0.9f);
            var lamp = new Color(1f, 0.97f, 0.6f);
            bool vertical = direction == 0 || direction == 2;
            bool forwardIsStart = direction == 0 || direction == 3;
            float length = vertical ? r.height : r.width, side = vertical ? r.width : r.height;

            // Posições medidas a partir da frente do carro.
            Rect Along(float from, float size, float inset, float width)
            {
                float start = forwardIsStart ? from : length - from - size;
                return vertical ? new Rect(r.x + inset, r.y + start, width, size)
                    : new Rect(r.x + start, r.y + inset, size, width);
            }

            Panel(Along(length * 0.14f, length * 0.14f, side * 0.16f, side * 0.68f), glass);
            Panel(Along(length * 0.80f, length * 0.08f, side * 0.20f, side * 0.60f), glass);
            Dot(Along(6, side * 0.16f, side * 0.12f, side * 0.16f), lamp);
            Dot(Along(6, side * 0.16f, side * 0.72f, side * 0.16f), lamp);
        }
    }
}
