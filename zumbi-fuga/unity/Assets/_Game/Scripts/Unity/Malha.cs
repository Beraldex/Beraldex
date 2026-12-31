using System.Collections.Generic;
using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>Monta malhas simples com cor em cada vértice, para o shader Fuga/Cores.</summary>
    sealed class Malha
    {
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        readonly List<Color> c = new List<Color>();
        readonly List<int> t = new List<int>();

        static readonly Dictionary<Color, Material> paints = new Dictionary<Color, Material>();

        /// <summary>Material compartilhado que tinge as partes marcadas com a cor dada.</summary>
        public static Material Tint(Color color)
        {
            if (!paints.TryGetValue(color, out var m)) paints[color] = m = new Material(Shader.Find("Fuga/Cores")) { color = color };
            return m;
        }

        /// <summary>Cor que não muda com a tinta do material.</summary>
        public static Color Fixed(float r, float g, float b) => new Color(r, g, b, 0);

        /// <summary>Caixa de cantos arredondados; com raio igual à metade do lado, vira esfera ou cápsula.</summary>
        public Malha Round(Vector3 center, Vector3 size, float radius, Color color, Quaternion? turn = null)
        {
            const int Around = 12, Up = 7;
            var q = turn ?? Quaternion.identity;
            var core = new Vector3(Mathf.Max(0, size.x / 2 - radius), Mathf.Max(0, size.y / 2 - radius), Mathf.Max(0, size.z / 2 - radius));
            // Quando um lado é menor que o raio, a esfera achata nesse lado.
            var r = new Vector3(Mathf.Min(radius, size.x / 2), Mathf.Min(radius, size.y / 2), Mathf.Min(radius, size.z / 2));
            int first = v.Count;
            for (int j = 0; j <= Up; j++)
                for (int i = 0; i <= Around; i++)
                {
                    float a = (i + .5f) * Mathf.PI * 2 / Around, b = (j / (float)Up - .5f) * Mathf.PI;
                    var d = new Vector3(Mathf.Cos(b) * Mathf.Cos(a), Mathf.Sin(b), Mathf.Cos(b) * Mathf.Sin(a));
                    var p = new Vector3(Side(d.x) * core.x + d.x * r.x, Side(d.y) * core.y + d.y * r.y, Side(d.z) * core.z + d.z * r.z);
                    v.Add(center + q * p);
                    n.Add(q * d);
                    c.Add(color);
                }
            for (int j = 0; j < Up; j++)
                for (int i = 0; i < Around; i++)
                {
                    int k = first + j * (Around + 1) + i, above = k + Around + 1;
                    t.AddRange(new[] { k, above, k + 1, k + 1, above, above + 1 });
                }
            return this;
        }

        static float Side(float x) => x < 0 ? -1 : 1;

        /// <summary>Caixa de cantos vivos. inside: as faces olham para dentro e não há tampa.</summary>
        public Malha Box(Vector3 center, Vector3 size, Color color, Quaternion? turn = null, bool inside = false)
        {
            var q = turn ?? Quaternion.identity;
            foreach (var d in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
            {
                if (inside && d == Vector3.up) continue;
                var a = d.y != 0 ? Vector3.right : Vector3.up;
                var b = Vector3.Cross(d, a);
                int k = v.Count;
                foreach (var (x, y) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
                {
                    v.Add(center + q * Vector3.Scale(d + a * x + b * y, size / 2));
                    n.Add(q * (inside ? -d : d));
                    c.Add(color);
                }
                // a x b = d: nesta ordem a face olha para fora.
                t.AddRange(inside ? new[] { k, k + 2, k + 1, k, k + 3, k + 2 } : new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
            }
            return this;
        }

        /// <summary>Tronco em pé com a ponta afiada.</summary>
        public Malha Stake(Vector3 foot, float radius, float height, Color color)
        {
            const int Sides = 7;
            int k = v.Count;
            for (int i = 0; i <= Sides; i++)
            {
                float a = i * Mathf.PI * 2 / Sides;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                v.Add(foot + d * radius); v.Add(foot + d * radius + Vector3.up * height); v.Add(foot + d * radius + Vector3.up * height); v.Add(foot + Vector3.up * (height + radius * 2));
                n.Add(d); n.Add(d); n.Add((d + Vector3.up).normalized); n.Add((d + Vector3.up).normalized);
                c.Add(color * .7f); c.Add(color); c.Add(color * 1.25f); c.Add(color * 1.35f);
            }
            for (int i = 0; i < Sides; i++)
            {
                int a = k + i * 4, b = a + 4;
                t.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1, a + 2, a + 3, b + 2 });
            }
            return this;
        }

        public Mesh Build()
        {
            var mesh = new Mesh();
            if (v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetColors(c);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
