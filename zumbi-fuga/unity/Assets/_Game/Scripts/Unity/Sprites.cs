using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>Desenha os sprites de Resources/Art (gerados por arte/gerar.js).</summary>
    static class Sprites
    {
        static readonly string[] Vehicles = { "fusca", "van", "onibus" };
        static readonly Texture2D[,] vehicles = new Texture2D[3, 2];
        static readonly Texture2D[] survivors = new Texture2D[4];
        static readonly Texture2D[,] zombies = new Texture2D[3, 2];
        static Texture2D survivorBody, coin;
        static readonly Texture2D[] buildings = new Texture2D[12];

        static Texture2D Load(string name) => Resources.Load<Texture2D>("Art/" + name);

        public static void Init()
        {
            for (int i = 0; i < 3; i++)
            {
                vehicles[i, 0] = Load(Vehicles[i] + "_cor");
                vehicles[i, 1] = Load(Vehicles[i] + "_det");
                for (int f = 0; f < 2; f++) zombies[i, f] = Load("zumbi_" + i + "_" + f);
            }
            for (int i = 0; i < 4; i++) survivors[i] = Load("sobrevivente_" + i);
            survivorBody = Load("sobrevivente_cor");
            coin = Load("moeda");
            for (int i = 0; i < buildings.Length; i++) buildings[i] = Load("construcao_" + i);
        }

        static void Draw(Rect rect, Texture2D texture, Color tint)
        {
            var previous = GUI.color;
            GUI.color = previous * tint;
            GUI.DrawTexture(rect, texture);
            GUI.color = previous;
        }

        /// <summary>
        /// Veículo ocupando o retângulo, virado para angle graus (0 = cima, 90 = direita).
        /// </summary>
        public static void Vehicle(Rect rect, int capacity, Color color, float angle)
        {
            int kind = capacity >= 10 ? 2 : capacity >= 6 ? 1 : 0;
            bool sideways = Mathf.Abs(Mathf.Sin(angle * Mathf.PI / 180f)) > 0.7f;
            var center = new Vector3(rect.x + rect.width / 2, rect.y + rect.height / 2, 0);
            float w = sideways ? rect.height : rect.width, h = sideways ? rect.width : rect.height;
            var upright = new Rect(center.x - w / 2, center.y - h / 2, w, h);

            // RotateAroundPivot erra com a tela escalada, então a matriz é composta à mão.
            var matrix = GUI.matrix;
            GUI.matrix = matrix * Matrix4x4.Translate(center) * Matrix4x4.Rotate(Quaternion.Euler(0, 0, angle))
                * Matrix4x4.Translate(new Vector3(-center.x, -center.y, 0));
            Draw(upright, vehicles[kind, 0], color);
            Draw(upright, vehicles[kind, 1], Color.white);
            GUI.matrix = matrix;
        }

        public static void Survivor(Rect rect, int variant, Color shirt)
        {
            Draw(rect, survivorBody, shirt);
            Draw(rect, survivors[variant % 4], Color.white);
        }

        public static void Coin(Rect rect) => Draw(rect, coin, Color.white);

        public static void Building(Rect rect, int index, Color tint) => Draw(rect, buildings[index], tint);

        public static void Zombie(Rect rect, int variant, float time)
        {
            int frame = (int)(time * 3 + variant * 0.7f) % 2;
            Draw(rect, zombies[variant % 3, frame], Color.white);
        }
    }
}
