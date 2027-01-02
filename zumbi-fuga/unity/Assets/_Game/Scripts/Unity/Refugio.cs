using System;
using System.Collections.Generic;
using FugaLotada.Core;
using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>
    /// O refúgio em 3D: começa com quase nada e vira uma pequena cidade cercada conforme o jogador salva pessoas.
    /// Usa a mesma câmera e o mesmo sol do estacionamento, que fica desligado enquanto este aparece.
    /// </summary>
    sealed partial class Refugio
    {
        sealed class Obra
        {
            public string Model;
            public Vector3 At, Front;      // onde fica e onde as pessoas param para visitar
            public float Yaw, Size, Top;
            public Obra(string model, float x, float z, float yaw, float frontX, float frontZ, float top, float size = 1)
            { Model = model; At = new Vector3(x, 0, z); Yaw = yaw; Front = new Vector3(frontX, 0, frontZ); Top = top; Size = size; }
        }

        // Mesma ordem de Progress.Buildings. A avenida (x perto de 0) fica sempre livre.
        static readonly Obra[] Plan =
        {
            new Obra("Cenario/sacos", -3.3f, -7.1f, 0, -1.6f, -5.9f, 1.6f),
            new Obra("Cenario/tenda", -4.3f, -3.6f, 200, -2.2f, -5.4f, 2.2f),
            new Obra("Refugio/fogueira", 3.9f, -3.2f, 0, 2.2f, -4.8f, 1.8f),
            new Obra("Refugio/poco", -4.5f, 1.4f, 180, -2.8f, .2f, 3.4f),
            new Obra("Refugio/estufa", 5.5f, 5.3f, 90, 2.3f, .8f, 4.3f),
            new Obra("Refugio/torre", 5.9f, 10.4f, 180, 4f, 8.6f, 7f),
            new Obra("Refugio/casa", -4.7f, 7.3f, 180, -3.6f, 4f, 6f),
            new Obra("Refugio/gerador", -3.1f, 11.9f, 160, -1.8f, 10.9f, 1.8f),
            new Obra("Refugio/clinica", -5.9f, 17f, 180, -4.6f, 12.9f, 3.4f),
            new Obra("Refugio/escola", 6.1f, 17.6f, 180, 4.6f, 13f, 4f, .8f),
            new Obra("Refugio/antena", -6.6f, 27.2f, 200, -5f, 24.9f, 4f),
            new Obra("Refugio/fonte", 0, 27f, 180, 1.9f, 25.3f, 3.2f)
        };

        /// <summary>Cada etapa do território: até que construção vale, meia largura e fundo.</summary>
        static readonly (int last, float half, float far)[] Stages = { (3, 7.4f, 5.6f), (6, 9f, 13.4f), (9, 10.8f, 23f), (99, 10.8f, 31f) };
        const float South = -7.6f;

        sealed class Morador
        {
            public Pessoa Who;
            public int Role;               // 0 passeia, 1 horta, 2 fogueira, 3 criança, 4 guarda, 5 médico, 6 especial
            public int Resident = -1;
            public Transform Hat;
            public readonly Queue<Vector3> Way = new Queue<Vector3>();
            public Vector3 Home, Base;
            public float Until, Phase;
        }

        readonly Camera camera;
        readonly Transform root;
        readonly Efeitos effects;
        readonly List<Morador> people = new List<Morador>();
        readonly List<Morador> zombies = new List<Morador>();
        readonly List<Vector3> route = new List<Vector3>();
        readonly GameObject[] buildings = new GameObject[Plan.Length];
        readonly float[] shownAt = new float[Plan.Length], touchedAt = new float[Plan.Length];
        Transform scene;
        Renderer fireGlow;
        System.Random rng;
        int built, stage;
        float half, far, openedAt, nextFlame, nextSmoke, nextDrop;
        Rect view;
        bool night;

        public Action<string> Sound = _ => { };
        public bool Open { get; private set; }

        /// <summary>Construção que está aparecendo agora, ou -1.</summary>
        public int Fresh { get; private set; } = -1;

        static float Now => Time.unscaledTime;

        int story = -1; // -1 sem oficina; 0 e 1 oficina vazia; 2 em conserto; 3 pronta

        public Refugio(Camera camera)
        {
            this.camera = camera;
            root = new GameObject("Refugio").transform;
            effects = new Efeitos(root, camera);
            root.gameObject.SetActive(false);
        }

        static int StageOf(int next)
        {
            int s = 0;
            while (Stages[s].last < next) s++;
            return s;
        }

        /// <summary>Monta o acampamento. seen: quantas construções o jogador já tinha visto; as outras surgem animadas.</summary>
        public void Show(int built, int seen, Rect area, Cidade city)
        {
            this.built = built;
            this.city = city;
            story = city.Story;
            gatherUntil = partyUntil = 0;
            seen = Mathf.Min(seen, built);
            Hide();
            Open = true;
            root.gameObject.SetActive(true);
            openedAt = Now;
            stage = StageOf(Mathf.Min(built, Plan.Length - 1));
            var before = Stages[StageOf(Mathf.Min(seen, Plan.Length - 1))];
            half = before.half;
            far = before.far;
            rng = new System.Random(built * 7 + 3);
            scene = new GameObject("cena").transform;
            scene.SetParent(root, false);
            Pessoa.Ground = _ => 0;
            Light();
            BuildGround();
            BuildFence();
            for (int i = 0; i < Plan.Length; i++)
            {
                buildings[i] = null;
                touchedAt[i] = -9;
                // Uma obra nova surge com calma; muitas de uma vez aparecem quase juntas.
                shownAt[i] = i < seen ? -9 : Now + 1.1f + (i - seen) * Mathf.Min(1.3f, 3.2f / Mathf.Max(1, built - seen));
                if (i < built) buildings[i] = Raise(i);
                else if (i == built) Site(Plan[i]);
            }
            Populate();
            for (int i = seen; i < built; i++) buildings[i].transform.localScale = Vector3.zero;
            Fit(area);
        }

        public void Hide()
        {
            Open = false;
            Fresh = -1;
            effects.Clear();
            people.Clear();
            zombies.Clear();
            fireGlow = null;
            if (scene != null) UnityEngine.Object.Destroy(scene.gameObject);
            scene = null;
            root.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- montagem

        /// <summary>Dia e noite acompanham o relógio do jogador.</summary>
        static Func<int> Hour = () => DateTime.Now.Hour;

        void Light() => night = Sky(camera, city.Clock);

        /// <summary>A luz do dia ou da noite, igual no assentamento e nas outras regiões. clock: 1 o relógio, 2 sempre dia, 3 sempre noite.</summary>
        internal static bool Sky(Camera camera, int clock)
        {
            int hour = clock == 2 ? 12 : clock == 3 ? 22 : Hour();
            bool night = hour >= 18 || hour < 6, gold = hour == 17 || hour == 6;
            var sun = UnityEngine.Object.FindAnyObjectByType<Light>();
            sun.color = night ? new Color(.62f, .72f, 1) : gold ? new Color(1, .70f, .45f) : new Color(1, .94f, .82f);
            sun.intensity = night ? .72f : 1.02f;
            sun.transform.rotation = Quaternion.Euler(night ? 58 : gold ? 34 : 50, night ? 40 : -38, 0);
            RenderSettings.ambientSkyColor = night ? new Color(.27f, .32f, .46f) : new Color(.52f, .57f, .64f);
            RenderSettings.ambientEquatorColor = night ? new Color(.22f, .24f, .33f) : new Color(.42f, .41f, .39f);
            RenderSettings.ambientGroundColor = new Color(.15f, .15f, .14f);
            camera.backgroundColor = new Color(.06f, .08f, .07f);
            return night;
        }

        void Floor(string texture, Color tone, float scale, float x, float z, float w, float h, float y)
        {
            var m = Modelos.Material("Chao", Modelos.Texture("M/Cenario/" + texture + "_Diffuse"), tone);
            m.SetFloat("_Escala", scale);
            var go = Modelos.Object("piso", Modelos.Quad, m, scene, false);
            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localScale = new Vector3(w, 1, h);
        }

        GameObject Prop(string path, float x, float z, float yaw, float size = 1)
        {
            var go = Modelos.Object(path, Modelos.Load(path), Modelos.Skin(path), scene);
            go.transform.localPosition = new Vector3(x, 0, z);
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.transform.localScale = Vector3.one * size;
            return go;
        }

        GameObject Shape(string name, Malha mesh, bool shadow = true) => Modelos.Object(name, mesh.Build(), Malha.Tint(Color.white), scene, shadow);

        float Roll(float from, float to) => Mathf.Lerp(from, to, (float)rng.NextDouble());

        void BuildGround()
        {
            var (_, w, z1) = Stages[stage];
            bool town = stage >= 2;
            Floor("leafy_grass", new Color(.80f, .88f, .66f), .16f, 0, 12, 140, 140, 0);
            Floor("grass_path_2", new Color(1.02f, .96f, .84f), .16f, 0, (South + z1) / 2, w * 2, z1 - South, .02f);
            // A estrada por onde os resgatados chegam e a avenida central.
            Floor("asphalt_02", new Color(.62f, .62f, .64f), .16f, 0, -11.4f, 140, 3.6f, .025f);
            string street = town ? "concrete_pavers" : "gravelly_sand";
            var stone = town ? new Color(1.25f, 1.2f, 1.12f) : new Color(1.05f, .96f, .82f);
            if (Pavement() is (string, Color) chosen) { street = chosen.Item1; stone = chosen.Item2; }
            Floor(street, stone, .2f, 0, (z1 - 9.6f) / 2, 2.9f, z1 + 9.6f, .03f);
            for (int i = 1; i < Mathf.Min(built + 1, Plan.Length - 1); i++)
            {
                var f = Plan[i].Front;
                Floor(street, stone, .2f, f.x / 2, f.z, Mathf.Abs(f.x) + 1, 1.5f, .028f);
            }
            if (stage == 3) Floor("concrete_pavers", new Color(1.4f, 1.35f, 1.28f), .2f, 0, 26.8f, 8.5f, 7.6f, .035f);

            // Mata em volta, fora da cerca.
            string[] trees = { "pinheiro", "bordo", "pinheiro" };
            for (int i = 0; i < 9; i++)
                foreach (int side in new[] { -1, 1 })
                {
                    float z = -6 + i * 5f + Roll(-1, 1);
                    if (z > z1 + 9) break;
                    Prop("Cenario/" + trees[(i + (side > 0 ? 1 : 0)) % 3], side * (w + Roll(2.6f, 4.2f)), z, Roll(0, 360), Roll(.7f, 1));
                }
            for (float x = -w + 1; x < w; x += 4.6f) Prop("Cenario/" + trees[rng.Next(3)], x, z1 + Roll(2.4f, 4), Roll(0, 360), Roll(.75f, 1.05f));

            // O ônibus e o carro que trouxeram as pessoas.
            Rescue(new Car { Id = 0, Color = 3, Capacity = 10, Length = 3 }, new Vector3(5.6f, 0, -11.2f), 90);
            if (built > 1) Rescue(new Car { Id = 1, Color = 1, Capacity = 4, Length = 2 }, new Vector3(-w + 1.6f, 0, -1), 172);
            // Com a oficina montada, o carro vermelho cede o lugar dele à ambulância.
            if (built > 4 && (story < 0 || stage > 1)) Rescue(new Car { Id = 2, Color = 0, Capacity = 6, Length = 2 }, new Vector3(-w + 1.7f, 0, story < 0 ? 3.6f : 8.3f), 8);
            if (built == 0) { Prop("Cenario/pneu", -2.6f, -2, 30); Prop("Cenario/barril", 3, -1, 0); }

            // Detalhes que aparecem com o tempo.
            if (built > 1) { if (DecorOf(Slot.Dog) == 0) Prop("Cenario/barril", -6.3f, -5.8f, 0); Prop("Cenario/palete", -6, -1.6f, 20); }
            if (built > 2) { Prop("Cenario/banco_praca", 3.9f, -5.3f, 0); Prop("Cenario/banco_praca", 6, -3.2f, -90); }
            if (built > 3) Prop("Cenario/tenda", 5.2f, -6, 160, .8f);
            if (built > 8) { if (story != 2) Prop("Cenario/ambulancia", -8.1f, 11.3f, 90, .8f); Prop("Cenario/maca", -2.6f, 14.6f, 20); }
            if (built > 9) { Prop("Cenario/banco_praca", 2.4f, 12.4f, 180); Prop("Cenario/banco_praca", 9, 12.4f, 180); }
            if (stage == 3)
            {
                Prop("Refugio/casa", 7.3f, 27.3f, 180, .85f);
                Prop("Cenario/banco_praca", -2.9f, 24, 180); Prop("Cenario/banco_praca", 2.9f, 29.6f, 0);
                Prop("Cenario/bordo", -3.4f, 29.6f, 40, .6f); Prop("Cenario/bordo", 3.3f, 24, 90, .5f);
            }
            // Depois do conserto, a ambulância muda para a clínica quando ela existe.
            if (story >= 0 && (story < 3 || built <= 8)) Workshop(w);
            if (built > 4) Garden();
            if (built > 7) Lamps(z1);
            if (built == Plan.Length)
            {
                // Do outro lado da estrada, as primeiras luzes do bairro vizinho.
                var m = new Malha();
                foreach (float x in new[] { -5.4f, -2.7f, 2.7f, 5.4f })
                {
                    m.Box(new Vector3(x, 1.1f, South - 6.4f), new Vector3(.1f, 2.2f, .1f), Malha.Fixed(.16f, .18f, .20f));
                    m.Round(new Vector3(x, 2.3f, South - 6.4f), Vector3.one * .42f, .2f, Malha.Fixed(2.3f, 1.8f, .9f));
                    Glow(x, South - 6.4f, 4.5f, new Color(1, .78f, .42f, night ? .5f : .28f));
                }
                Shape("vizinhos", m);
            }
            Souvenirs(z1);
        }

        /// <summary>A oficina do Nando, perto da entrada: vazia, com a ambulância em conserto e, no fim, pronta para sair.</summary>
        void Workshop(float w)
        {
            // A horta ocupa o primeiro lugar, e a oficina passa para junto da cerca.
            bool moved = built > 4;
            var at = moved ? new Vector3(-w + 1.7f, 0, 3.4f) : new Vector3(5.2f, 0, .9f);
            float k = moved ? .5f : 1;
            if (story < 3)
            {
                Prop("Cenario/cone", at.x + 1.9f * k, at.z - (moved ? 1.9f : 1.2f), 0);
                Prop("Cenario/pneu", at.x - 1.7f * k, at.z - (moved ? 2.1f : 1.3f), 40);
                Prop("Cenario/palete", at.x + 1.5f * k, at.z + (moved ? 2.6f : 1.2f), 15);
                Prop("Cenario/barril", at.x - 1.8f * k, at.z + (moved ? 2.5f : 1.2f), 0);
            }
            if (story >= 2) Prop("Cenario/ambulancia", at.x, at.z, moved ? 0 : 90, moved ? .7f : .8f);
            if (story == 3 && !moved) Prop("Cenario/maca", at.x - 2.1f, at.z + .9f, 70);
        }

        void Rescue(Car car, Vector3 at, float yaw)
        {
            var v = new Veiculo(car, scene);
            v.Paint(Cenario.Colors[car.Color], false, 1);
            v.Fill(0, Color.white);
            v.HideArrow();
            v.Place(at, yaw);
        }

        /// <summary>Canteiros com verduras ao lado da estufa.</summary>
        void Garden()
        {
            var m = new Malha();
            Color[] flowers = { Malha.Fixed(.95f, .32f, .30f), Malha.Fixed(.98f, .80f, .20f), Malha.Fixed(.95f, .95f, .95f), Malha.Fixed(.85f, .45f, .85f) };
            Color soil = Malha.Fixed(.24f, .16f, .10f), green = Malha.Fixed(.26f, .52f, .16f), light = Malha.Fixed(.46f, .68f, .22f), red = Malha.Fixed(.82f, .16f, .09f), wood = Malha.Fixed(.45f, .30f, .18f);
            for (int r = 0; r < 3; r++)
            {
                float z = -.35f + r * 1.1f;
                if (city.Crop == 2) for (int i = 0; i < 4; i++) m.Round(new Vector3(3.9f + i * 1.07f, .25f, z), new Vector3(1, 1.25f, .8f), .4f, Malha.Fixed(.62f, .86f, .90f));
                m.Box(new Vector3(5.5f, .1f, z), new Vector3(4.6f, .2f, .72f), wood);
                m.Box(new Vector3(5.5f, .13f, z), new Vector3(4.44f, .2f, .56f), soil);
                for (int i = 0; i < 9; i++)
                {
                    var p = new Vector3(3.5f + i * .5f, .3f, z);
                    float s = Roll(.26f, .4f);
                    if (city.Crop == 3)
                    {
                        m.Round(p, new Vector3(s, s, s), s / 2, green);
                        m.Round(p + Vector3.up * .2f, Vector3.one * .26f, .12f, flowers[(i + r) % flowers.Length]);
                        continue;
                    }
                    m.Round(p, new Vector3(s, s * (r == 1 ? 1.7f : .9f), s), s / 2, r == 1 ? green : i % 2 == 0 ? light : green);
                    if (r == 1) m.Round(p + new Vector3(.08f, .22f, -.14f), Vector3.one * .15f, .075f, red);
                }
            }
            Shape("horta", m);
        }

        void Lamps(float z1)
        {
            var m = new Malha();
            Color iron = Malha.Fixed(.16f, .18f, .20f), glow = Malha.Fixed(2.2f, 1.9f, 1.2f);
            for (float z = -5; z < z1 - 2; z += 6.2f)
                foreach (int side in new[] { -1, 1 })
                {
                    float x = side * 1.75f;
                    m.Box(new Vector3(x, 1.4f, z), new Vector3(.12f, 2.8f, .12f), iron);
                    m.Round(new Vector3(x, 2.9f, z), Vector3.one * .4f, .2f, glow);
                    Glow(x, z, night ? 5.5f : 2.2f, new Color(1, .78f, .42f, night ? .42f : .12f));
                }
            Shape("postes", m);
        }

        Renderer Glow(float x, float z, float size, Color color) =>
            Modelos.Mark("brilho", color, scene, x, .07f, z, size, size, 2).GetComponent<Renderer>();

        /// <summary>Cerca de troncos com portão ao sul. Antes da barricada, só algumas estacas soltas.</summary>
        void BuildFence()
        {
            var (_, w, z1) = Stages[stage];
            var m = new Malha();
            float high = stage == 0 ? 1.05f : stage == 1 ? 1.5f : 1.9f, step = stage == 0 ? .5f : .44f;
            void Post(float x, float z)
            {
                if (built == 0 && rng.Next(5) > 0) return;
                float shade = Roll(.8f, 1.15f);
                m.Stake(new Vector3(x + Roll(-.04f, .04f), 0, z + Roll(-.04f, .04f)), step * .46f, high * Roll(.9f, 1.1f), Malha.Fixed(.46f * shade, .32f * shade, .20f * shade));
            }
            float sandbags = built > 0 ? 4.8f : 1.9f;
            for (float x = sandbags; x <= w; x += step) { Post(x, South); Post(-x, South); }
            for (float x = -w; x <= w; x += step) Post(x, z1);
            for (float z = South; z <= z1; z += step) { Post(-w, z); Post(w, z); }
            foreach (int side in new[] { -1, 1 })
            {
                // Pilares do portão com bandeira.
                m.Stake(new Vector3(side * 1.75f, 0, South), .2f, 2.8f, Malha.Fixed(.40f, .27f, .17f));
                Leaf(m, side);
            }
            // A viga e a placa em cima fazem a entrada aparecer de longe.
            m.Box(new Vector3(0, 2.75f, South), new Vector3(4.3f, .26f, .3f), city.Gate == 2 ? Malha.Fixed(.55f, .60f, .66f) : city.Gate == 3 ? Malha.Fixed(.95f, .70f, .18f) : Malha.Fixed(.44f, .30f, .18f));
            m.Box(new Vector3(0, 2.8f, South - .17f), new Vector3(1.7f, .62f, .08f), stage > 1 ? Malha.Fixed(.90f, .42f, .08f) : Malha.Fixed(.70f, .52f, .30f));
            Shape("cerca", m);
        }

        /// <summary>Uma folha do portão, fechada: tábuas em pé, duas travessas e uma escora de ferro na diagonal.</summary>
        void Leaf(Malha m, int side)
        {
            const float wide = 1.5f, high = 2.05f;
            Color rail = city.Gate == 2 ? Malha.Fixed(.30f, .36f, .42f) : city.Gate == 3 ? Malha.Fixed(.62f, .40f, .08f) : stage > 1 ? Malha.Fixed(.30f, .33f, .36f) : Malha.Fixed(.34f, .22f, .13f), iron = Malha.Fixed(.20f, .22f, .24f);
            for (int i = 0; i < 5; i++)
            {
                float shade = Roll(.88f, 1.12f);
                m.Box(new Vector3(side * (.17f + i * .305f), high / 2 + .06f, South), new Vector3(.28f, high * Roll(.96f, 1.03f), .1f), city.Gate == 2 ? Malha.Fixed(.62f * shade, .68f * shade, .74f * shade) : city.Gate == 3 ? Malha.Fixed(.98f * shade, .74f * shade, .22f * shade) : Malha.Fixed(.62f * shade, .44f * shade, .27f * shade));
            }
            var middle = new Vector3(side * (wide / 2 + .04f), 0, South - .09f);
            foreach (float y in new[] { .42f, 1.72f }) m.Box(middle + Vector3.up * y, new Vector3(wide, .17f, .1f), rail);
            m.Box(middle + Vector3.up * 1.07f, new Vector3(Mathf.Sqrt(wide * wide + 1.69f) - .1f, .14f, .09f), rail, Quaternion.Euler(0, 0, side * -41));
            m.Box(new Vector3(side * .1f, 1.07f, South - .16f), new Vector3(.09f, .4f, .09f), iron);
        }

        static readonly Dictionary<int, Material>[] gear = new Dictionary<int, Material>[4];

        GameObject Raise(int i)
        {
            var o = Plan[i];
            var go = new GameObject("construcao" + i);
            go.transform.SetParent(scene, false);
            go.transform.localPosition = o.At;
            var body = Modelos.Object(o.Model, Modelos.Load(o.Model), Modelos.Skin(o.Model), go.transform);
            body.transform.localRotation = Quaternion.Euler(0, o.Yaw, 0);
            body.transform.localScale = Vector3.one * o.Size;
            if (i == 0)
            {
                // A barricada guarda os dois lados do portão.
                var other = Modelos.Object(o.Model, Modelos.Load(o.Model), Modelos.Skin(o.Model), go.transform);
                other.transform.localPosition = new Vector3(-o.At.x * 2, 0, 0);
            }
            // Torre, gerador e antena no acabamento escolhido na oficina de protótipos.
            if (city.Gear > 1 && (i == 5 || i == 7 || i == 10))
            {
                if (gear[city.Gear] == null) gear[city.Gear] = new Dictionary<int, Material>();
                if (!gear[city.Gear].TryGetValue(i, out var finish)) gear[city.Gear][i] = finish = new Material(Modelos.Skin(o.Model)) { color = city.Gear == 2 ? new Color(1.35f, .82f, .56f) : new Color(.72f, 1, 1.4f) };
                foreach (var r in body.GetComponentsInChildren<Renderer>()) r.sharedMaterial = finish;
                if (city.Gear == 3) Glow(o.At.x, o.At.z, 6, new Color(.3f, .7f, 1, .45f));
            }
            if (i == 2) fireGlow = Glow(o.At.x, o.At.z, 7, new Color(1, .5f, .15f, .4f));
            return go;
        }

        /// <summary>Terreno marcado da próxima construção.</summary>
        void Site(Obra o)
        {
            var size = Modelos.Load(o.Model).bounds.size * o.Size;
            float w = Mathf.Clamp(size.x, 2, 7), d = Mathf.Clamp(size.z, 1.6f, 6);
            Floor("brown_mud_dry", new Color(1.1f, 1, .9f), .2f, o.At.x, o.At.z, w, d, .04f);
            var m = new Malha();
            Color wood = Malha.Fixed(.62f, .45f, .27f), tape = Malha.Fixed(.98f, .72f, .08f);
            foreach (int x in new[] { -1, 1 })
                foreach (int z in new[] { -1, 1 }) m.Stake(o.At + new Vector3(x * w / 2, 0, z * d / 2), .08f, .8f, wood);
            foreach (int s in new[] { -1, 1 })
            {
                m.Box(o.At + new Vector3(0, .65f, s * d / 2), new Vector3(w, .1f, .03f), tape);
                m.Box(o.At + new Vector3(s * w / 2, .65f, 0), new Vector3(.03f, .1f, d), tape);
            }
            for (int i = 0; i < 4; i++) m.Box(o.At + new Vector3(-w * .2f, .08f + i * .13f, 0), new Vector3(1.5f, .11f, .35f), wood * (1 - i % 2 * .12f), Quaternion.Euler(0, 20 + i * 4, 0));
            Shape("terreno", m);
            if (o != Plan[0]) Prop("Cenario/cone", o.At.x + w * .3f, o.At.z - d * .25f, 0);
        }

        // ---------------------------------------------------------------- moradores

        Morador Add(string model, int role, Vector3 at, bool child = false)
        {
            var p = new Pessoa(model, role < 0, scene, people.Count * 5 + zombies.Count * 3 + 2, role >= 0, child) { RestYaw = Roll(120, 240) };
            p.Place(at);
            var m = new Morador { Who = p, Role = role, Home = at, Phase = Roll(0, 6.28f), Until = Now + Roll(0, 4) };
            (role < 0 ? zombies : people).Add(m);
            return m;
        }

        void Populate()
        {
            // O navegador do celular aguenta menos gente: quem tem nome entra primeiro e os figurantes só completam a cidade.
            bool web = Application.platform == RuntimePlatform.WebGLPlayer;
            int most = web ? 8 : 10, k = built, room = web ? 13 : 99;
            string Next() => Modelos.Survivors[k++ % Modelos.Survivors.Length];
            bool Fits() => people.Count < room;
            route.Clear();
            route.Add(new Vector3(-.6f, 0, -6)); route.Add(new Vector3(.7f, 0, 1.5f));
            for (int i = 0; i < built; i++) route.Add(Plan[i].Front);
            AddResidents(Stages[stage].half);
            AddFound();
            if (city.Family)
            {
                Add("Female_Adult_01", 5, new Vector3(-7.4f, 0, 21)); Add("Male_Adult_02", 5, new Vector3(-6.2f, 0, 21.6f));
                Add("Female_Adult_05", 3, new Vector3(-6.8f, 0, 22.6f), true).Base = new Vector3(-6.6f, 0, 21.8f);
            }
            if (built > 5)
            {
                var guard = Add("Male_Adult_14", 4, Plan[5].At + new Vector3(0, TowerFloor, -1.1f)).Who;
                guard.Go.transform.localScale = Vector3.one * .66f;
                guard.RestYaw = 180;
            }
            if (built > 8) Add("Medical_Male_01", 5, Plan[8].Front).Who.RestYaw = 170;
            if (built > 4) for (int i = 0; i < 2; i++) Add(Next(), 1, new Vector3(4f + i * 2.4f, 0, .2f + i * 1.1f));
            if (built > 1)
            {
                Add(Next(), 3, Plan[1].At + Vector3.right * 2.4f, true); Add(Next(), 3, Plan[1].At + Vector3.left * 2.4f, true);
                if (built > 9 && Fits()) Add(Next(), 3, Plan[1].At + Vector3.back * 2.2f, true);
            }
            if (built > 2)
                for (int i = 0; i < 2 && Fits(); i++)
                {
                    float a = 200 + i * 75;
                    var at = Plan[2].At + Quaternion.Euler(0, a, 0) * Vector3.forward * 1.9f;
                    Add(Next(), 2, at).Who.RestYaw = a + 180;
                }
            int walkers = Mathf.Min(most, 2 + built);
            for (int i = 0; i < walkers && Fits(); i++) Add(Next(), 0, route[i % route.Count] + new Vector3(Roll(-.5f, .5f), 0, Roll(-.3f, .3f)));

            string[] dead = Modelos.Zombies;
            for (int i = 0; i < 3; i++) Add(dead[(i + built) % dead.Length], -1, new Vector3(-8 + i * 2.6f, 0, -9.4f - i % 2 * (DecorOf(Slot.Vehicle) > 0 ? .3f : 1.4f)));
        }

        const float TowerFloor = 3.88f;

        void Live(Morador m, float now, float dt)
        {
            var p = m.Who;
            switch (m.Role)
            {
                case 0:
                case 5:
                case 6:
                    p.Speed = now < gatherUntil ? 3.4f : 1.5f;
                    if (p.Moving) break;
                    if (m.Way.Count > 0) { p.Target = m.Way.Dequeue(); break; }
                    if (now < m.Until) break;
                    m.Until = now + UnityEngine.Random.Range(3f, 9f);
                    if (m.Role == 6)
                    {
                        // Fica por perto do seu lugar; na fogueira e em casa, sossega.
                        int spot = city.Spot[m.Resident];
                        float roam = spot == 0 ? .8f : 0;
                        p.Target = m.Home + new Vector3(UnityEngine.Random.Range(-roam, roam), 0, UnityEngine.Random.Range(-roam, roam) * .4f);
                        p.RestYaw = spot == 1 ? Quaternion.LookRotation(Plan[2].At - m.Home).eulerAngles.y : 180;
                        break;
                    }
                    if (m.Role == 5) { p.Target = m.Home + new Vector3(UnityEngine.Random.Range(-1.4f, 1.2f), 0, UnityEngine.Random.Range(-.4f, .3f)); break; }
                    // Vai pela avenida, para não atravessar as casas.
                    var to = route[UnityEngine.Random.Range(0, route.Count)] + new Vector3(UnityEngine.Random.Range(-.6f, .6f), 0, UnityEngine.Random.Range(-.35f, .35f));
                    float lane = m.Phase > 3.1f ? .75f : -.75f;
                    if (Mathf.Abs(p.Position.x) > 1.4f) m.Way.Enqueue(new Vector3(lane, 0, p.Position.z));
                    m.Way.Enqueue(new Vector3(lane, 0, to.z));
                    m.Way.Enqueue(to);
                    break;
                case 1:
                    // Trabalha abaixado e muda de canteiro de vez em quando.
                    p.Speed = .9f;
                    bool work = !p.Moving;
                    p.Stoop = Mathf.MoveTowards(p.Stoop, work ? .75f + .25f * Mathf.Sin(now * 3.2f + m.Phase) : 0, dt * 2);
                    if (!work || now < m.Until) break;
                    m.Until = now + UnityEngine.Random.Range(4f, 9f);
                    p.Target = new Vector3(UnityEngine.Random.Range(3.6f, 7.2f), 0, m.Home.z);
                    p.RestYaw = m.Phase > 3.1f ? 0 : 180;
                    break;
                case 3:
                    // Pega-pega em volta da barraca.
                    float a = now * 1.15f + m.Phase + Mathf.Sin(now * .6f + m.Phase) * .5f;
                    p.Speed = 3.6f;
                    if (Mathf.Sin(now * .37f + m.Phase) > -.75f) p.Target = m.Base != Vector3.zero ? m.Base + new Vector3(Mathf.Cos(a) * 1.3f, 0, Mathf.Sin(a)) : Plan[1].At + new Vector3(Mathf.Cos(a) * 2.7f, 0, Mathf.Sin(a) * 2.3f);
                    break;
                case 4:
                    p.RestYaw = 180 + Mathf.Sin(now * .35f) * 95;
                    break;
                case -1:
                    // Ronda do lado de fora, sem conseguir entrar.
                    p.Speed = .7f;
                    p.Slack = .6f;
                    p.Target = m.Home + new Vector3(Mathf.Sin(now * .13f + m.Phase) * 2.2f, 0, Mathf.Cos(now * .1f + m.Phase) * .5f);
                    p.RestYaw = 0;
                    break;
            }
        }

        // ---------------------------------------------------------------- câmera e toque

        public void Fit(Rect area)
        {
            view = area;
            if (!Open || area.width < 10) return;
            var rotation = Quaternion.Euler(52, 0, 0);
            camera.transform.rotation = rotation;
            float side = Close ? Mathf.Min(half, 8.2f) + .6f : half + 1.2f, bottom = South - (Close ? 5.6f : 4.4f), top = Close ? 4.5f : far + 2.5f;
            var corners = new[] { new Vector3(-side, 0, bottom), new Vector3(side, 0, bottom), new Vector3(-side, 0, top), new Vector3(side, 0, top) };
            float distance = 90;
            var look = new Vector3(0, 0, (top + bottom) / 2);
            for (int i = 0; i < 24; i++)
            {
                camera.transform.position = look - rotation * Vector3.forward * distance;
                float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
                foreach (var c in corners)
                {
                    var s = camera.WorldToScreenPoint(c);
                    x0 = Mathf.Min(x0, s.x); x1 = Mathf.Max(x1, s.x); y0 = Mathf.Min(y0, s.y); y1 = Mathf.Max(y1, s.y);
                }
                float zoom = Mathf.Max((x1 - x0) / area.width, (y1 - y0) / area.height);
                distance *= Mathf.Lerp(1, zoom, .8f);
                float unit = 2 * distance * Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad / 2) / Screen.height;
                look.z += ((y0 + y1) / 2 - area.center.y) * unit / Mathf.Sin(52 * Mathf.Deg2Rad);
                look.x += ((x0 + x1) / 2 - area.center.x) * unit;
            }
        }

        public int RoleOf(int person) => people[person].Role;
        public Vector2 Screen2(Vector3 p) => camera.WorldToScreenPoint(p);
        public Vector3 Top(int i) => Plan[i].At + Vector3.up * Plan[i].Top;
        public Vector3 Head(int person) => people[person].Who.Position + Vector3.up * (people[person].Role == 3 ? 1.6f : 2.5f);

        /// <summary>O que está sob o dedo: uma pessoa, uma construção (ou o próximo terreno), ou nada (-1, -1).</summary>
        public (int person, int building, int resident) Pick(Vector2 screen)
        {
            float unit = Vector2.Distance(Screen2(Vector3.zero), Screen2(Vector3.right)), best = unit * 1.1f;
            int who = -1, what = -1;
            if (max != null && Vector2.Distance(screen, Screen2(max.Position + Vector3.up * .6f)) < best) { max.Cheer(); return (-1, -1, 5); }
            for (int i = 0; i < people.Count; i++)
            {
                float d = Vector2.Distance(screen, Screen2(people[i].Who.Position + Vector3.up));
                if (d < best) { best = d; who = i; }
            }
            // O guarda ocupa quase toda a Torre: tocar nele é tocar na Torre, que abre as expedições.
            if (who >= 0 && people[who].Role == 4) { touchedAt[5] = Now; return (-1, 5, -1); }
            if (who >= 0) return (who, -1, people[who].Resident);
            best = 1;
            for (int i = 0; i < Plan.Length && i <= built; i++)
            {
                var size = Modelos.Load(Plan[i].Model).bounds.size;
                float reach = Mathf.Max(1.4f, Mathf.Max(size.x, size.z) * .55f * Plan[i].Size) * unit;
                float d = Vector2.Distance(screen, Screen2(Plan[i].At + Vector3.up * (i < built ? Plan[i].Top * .35f : 0))) / reach;
                if (d < best) { best = d; what = i; }
            }
            if (what >= 0 && what < built)
            {
                touchedAt[what] = Now;
                effects.Dust(Plan[what].At + Vector3.up * .2f, 5, new Color(.85f, .8f, .7f, .4f), 1.4f);
            }
            return (-1, what, -1);
        }

        // ---------------------------------------------------------------- quadro a quadro

        public void Update()
        {
            if (!Open) return;
            float now = Now, dt = Mathf.Min(.05f, Time.unscaledDeltaTime);

            // O território cresce diante do jogador.
            var goal = Stages[stage];
            if (now > openedAt + .6f && (half != goal.half || far != goal.far))
            {
                float k = 1 - Mathf.Exp(-2.2f * dt);
                half = Mathf.Abs(goal.half - half) < .02f ? goal.half : Mathf.Lerp(half, goal.half, k);
                far = Mathf.Abs(goal.far - far) < .05f ? goal.far : Mathf.Lerp(far, goal.far, k);
                Fit(view);
            }

            Fresh = -1;
            for (int i = 0; i < built; i++)
            {
                float t = now - shownAt[i];
                if (t > 0 && t < 2.6f) Fresh = i;
                var go = buildings[i].transform;
                if (t < 0) { go.localScale = Vector3.zero; continue; }
                if (go.localScale == Vector3.zero)
                {
                    Sound("obra");
                    effects.Dust(Plan[i].At + Vector3.up * .4f, 16, new Color(.8f, .72f, .6f, .6f), 2.4f);
                }
                if (t < 1.1f)
                {
                    // Sobe do chão, passa um pouco do tamanho e assenta.
                    float e = t / 1.1f, up = 1 - Mathf.Exp(-6 * e) * Mathf.Cos(e * 11);
                    go.localScale = new Vector3(Mathf.Lerp(.6f, 1, Mathf.Clamp01(e * 3)), Mathf.Max(.02f, up), Mathf.Lerp(.6f, 1, Mathf.Clamp01(e * 3)));
                    if (e > .5f && e - dt / 1.1f <= .5f) { effects.Burst(Top(i), 22, new Color(1, .6f, .15f), 6); Sound("moeda"); }
                    continue;
                }
                float b = now - touchedAt[i];
                go.localScale = b < .5f ? new Vector3(1 - Mathf.Sin(b * 18) * .04f * (1 - b * 2), 1 + Mathf.Sin(b * 18) * .08f * (1 - b * 2), 1 - Mathf.Sin(b * 18) * .04f * (1 - b * 2)) : Vector3.one;
            }

            foreach (var m in people) { Live(m, now, dt); m.Who.Update(dt); }
            foreach (var m in zombies) { Live(m, now, dt); m.Who.Update(dt); }
            UpdateLife(now, dt);
            Ambience(now);
            effects.Update(now);
        }

        bool Ready(int i) => built > i && Now > shownAt[i] + 1;

        /// <summary>Fogo, fumaça da chaminé e água da fonte.</summary>
        void Ambience(float now)
        {
            if (fireGlow != null)
            {
                float flick = .75f + .15f * Mathf.Sin(now * 9) + .1f * Mathf.Sin(now * 23);
                fireGlow.sharedMaterial.color = new Color(1, .5f, .15f, Ready(2) ? flick * (night ? .75f : .35f) : 0);
            }
            if (Ready(2) && now > nextFlame)
            {
                nextFlame = now + .07f;
                var at = Plan[2].At + new Vector3(UnityEngine.Random.Range(-.3f, .3f), .45f, UnityEngine.Random.Range(-.3f, .3f));
                effects.Add("brilho", at, Vector3.up * UnityEngine.Random.Range(1.2f, 2.2f), UnityEngine.Random.value < .4f ? new Color(1, .85f, .35f, .85f) : new Color(1, .38f, .08f, .8f), .6f, .95f, .25f);
            }
            if (now > nextSmoke)
            {
                nextSmoke = now + .38f;
                if (Ready(2)) effects.Add("brilho", Plan[2].At + Vector3.up * 1.6f, new Vector3(.25f, 1.1f, 0), new Color(.5f, .5f, .5f, .22f), 2.4f, .7f, 3);
                if (Ready(6)) effects.Add("brilho", Plan[6].At + new Vector3(2.2f, 5.9f, 0), new Vector3(.3f, .9f, 0), new Color(.85f, .85f, .85f, .3f), 2.6f, .6f, 3.2f);
            }
            if (Ready(11) && now > nextDrop)
            {
                nextDrop = now + .05f;
                float a = UnityEngine.Random.value * Mathf.PI * 2;
                effects.Add("disco", Plan[11].At + Vector3.up * 3.1f, new Vector3(Mathf.Cos(a) * .85f, 2.3f, Mathf.Sin(a) * .85f), new Color(.75f, .9f, 1, .75f), .85f, .12f, 1, 9);
            }
        }

        public void LateUpdate()
        {
            if (!Open) return;
            float dt = Mathf.Min(.05f, Time.unscaledDeltaTime);
            foreach (var m in people) m.Who.LateUpdate(dt);
            LateLife();
            foreach (var m in zombies) m.Who.LateUpdate(dt);
        }
    }
}
