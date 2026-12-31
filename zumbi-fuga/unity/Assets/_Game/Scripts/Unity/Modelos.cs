using System.Collections.Generic;
using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>Carrega modelos, materiais e malhas simples usadas no cenário 3D.</summary>
    static class Modelos
    {
        static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static Mesh quad, box;

        public static readonly string[] Survivors =
        {
            "Female_Adult_01", "Male_Adult_01", "Female_Adult_02", "Male_Adult_08",
            "Male_Adult_02", "Female_Adult_05", "Male_Adult_06", "Male_Adult_14"
        };
        public static readonly string[] Zombies =
            { "Business_Male_01", "Medical_Male_01", "Female_Adult_09", "Police_Male_01", "Male_Adult_11" };

        public static Texture2D Texture(string path)
        {
            if (!textures.TryGetValue(path, out var t)) textures[path] = t = Resources.Load<Texture2D>(path);
            return t;
        }

        public static Texture2D Ui(string name) => Texture("UI/" + name);

        public static Material Material(string shader, Texture2D texture, Color color) =>
            new Material(Shader.Find("Fuga/" + shader)) { mainTexture = texture, color = color };

        static readonly Dictionary<string, Material> skins = new Dictionary<string, Material>();
        static readonly Dictionary<Color, Material> paints = new Dictionary<Color, Material>();

        /// <summary>Material dos objetos de cenário, dividido entre as cópias para desenhar mais rápido.</summary>
        public static Material Skin(string path)
        {
            if (!skins.TryGetValue(path, out var m))
                skins[path] = m = new Material(Shader.Find(path == "Cenario/carrinho" ? "Fuga/Grade" : "Fuga/Objeto")) { mainTexture = Texture("M/" + path), color = Color.white, enableInstancing = true };
            return m;
        }

        static Material dots;
        /// <summary>Discos da interface desenhados juntos; a cor vem de cada vértice.</summary>
        public static Material Dots => dots != null ? dots : dots = Material("Ponto", Ui("disco"), Color.white);

        /// <summary>Tinta de chão de uma cor só.</summary>
        public static Material Paint(Color c)
        {
            if (!paints.TryGetValue(c, out var m)) paints[c] = m = new Material(Shader.Find("Fuga/Marca")) { mainTexture = Texture2D.whiteTexture, color = c, renderQueue = 2990 };
            return m;
        }

        public static Mesh Load(string path)
        {
            if (!meshes.TryGetValue(path, out var mesh))
            {
                var prefab = Resources.Load<GameObject>("M/" + path);
                meshes[path] = mesh = prefab.GetComponentInChildren<MeshFilter>().sharedMesh;
            }
            return mesh;
        }

        public static GameObject Object(string name, Mesh mesh, Material material, Transform parent, bool shadow = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = shadow
                ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        /// <summary>Quadrado de lado 1 deitado no chão, com o topo da imagem para +Z.</summary>
        public static Mesh Quad
        {
            get
            {
                if (quad != null) return quad;
                quad = new Mesh
                {
                    vertices = new[] { new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f) },
                    uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) },
                    normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up },
                    triangles = new[] { 0, 1, 2, 0, 2, 3 }
                };
                return quad;
            }
        }

        /// <summary>Caixa de lado 1 apoiada no chão.</summary>
        public static Mesh Box
        {
            get
            {
                if (box != null) return box;
                var v = new List<Vector3>();
                var n = new List<Vector3>();
                var t = new List<int>();
                foreach (var d in new[] { Vector3.up, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
                {
                    var a = d == Vector3.up ? Vector3.right : Vector3.Cross(Vector3.up, d);
                    var b = Vector3.Cross(d, a);
                    int i = v.Count;
                    foreach (var (x, y) in new[] { (-1, -1), (-1, 1), (1, 1), (1, -1) })
                    {
                        v.Add((d + a * x + b * y) * .5f + Vector3.up * .5f);
                        n.Add(d);
                    }
                    t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
                }
                box = new Mesh { vertices = v.ToArray(), normals = n.ToArray(), uv = new Vector2[v.Count] };
                // A ordem dos vértices depende do eixo; garante que cada face olhe para fora.
                for (int i = 0; i < t.Count; i += 3)
                {
                    var face = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                    if (Vector3.Dot(face, n[t[i]]) < 0) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
                }
                box.triangles = t.ToArray();
                return box;
            }
        }

        public static GameObject Mark(string texture, Color color, Transform parent, float x, float y, float z, float w, float h, int order = 0)
        {
            var go = Object(texture, Quad, Material("Marca", Ui(texture), color), parent, false);
            go.GetComponent<Renderer>().sharedMaterial.renderQueue = 3000 + order;
            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localScale = new Vector3(w, 1, h);
            return go;
        }
    }
}
