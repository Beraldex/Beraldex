using System;
using System.Collections.Generic;
using FugaLotada.Core;
using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>
    /// Uma região da cidade em 3D. Só uma existe por vez: abrir outra destrói a anterior, e os modelos e materiais são divididos.
    /// As regras ficam em Core/Regions.cs e Core/Districts.cs; aqui só se desenha o que o progresso diz.
    /// </summary>
    sealed partial class Distrito
    {
        /// <summary>Lugar de cada marco, pelo número permanente: centro, tamanho do terreno e altura do aviso.</summary>
        static readonly (float x, float z, float w, float d, float top)[] Places =
        {
            // bairro residencial
            (0, -4.6f, 9, 3, 3.6f), (-5.7f, 1.6f, 6.2f, 6, 5.6f), (0, 17.4f, 10, 8, 4.4f), (5.7f, 1.2f, 6.2f, 6, 2.6f), (-5.7f, 9.4f, 6.2f, 5.6f, 5), (5.7f, 9, 6.2f, 5.6f, 3.6f), (0, 26.4f, 8, 4.4f, 4.6f),
            // distrito industrial
            (-5.7f, .6f, 6.2f, 6, 2.6f), (5.7f, .6f, 6.2f, 5.6f, 4.2f), (-5.7f, 8.8f, 6.2f, 5.6f, 4.2f), (5.7f, 8.8f, 6.2f, 5.6f, 3.4f), (-5.7f, 17, 6.2f, 5.6f, 6.4f), (5.7f, 17, 6.2f, 5.6f, 4), (0, 26, 13, 6.4f, 6),
            // base militar
            (-5.7f, .8f, 6.2f, 5.6f, 5), (5.7f, .8f, 6.2f, 5.6f, 4), (-5.7f, 8.8f, 6.2f, 5.6f, 3.4f), (5.7f, 8.8f, 6.2f, 5.6f, 2.8f), (-5.7f, 17, 6.2f, 6, 3.4f), (5.7f, 17, 6.2f, 5.6f, 6.6f), (0, 26, 11, 6, 4.6f),
            // centro de pesquisa
            (-5.7f, .6f, 6.2f, 5.6f, 4.4f), (5.7f, .6f, 6.2f, 5.6f, 3.4f), (-5.7f, 8.6f, 6.2f, 5.6f, 3.8f), (5.7f, 8.6f, 6.2f, 5.6f, 5.4f), (-5.7f, 16.6f, 6.2f, 5.6f, 4.2f), (5.7f, 16.6f, 6.2f, 5.6f, 4.2f),
            (-5.7f, 24.6f, 6.2f, 5.6f, 4.4f), (5.7f, 24.6f, 6.2f, 5.6f, 4.4f), (0, 33, 8, 6.4f, 7.4f),
            // cidade fortificada
            (-5.7f, .6f, 6.2f, 5.6f, 3.8f), (0, -6.6f, 9, 2, 5), (5.7f, .6f, 6.2f, 5.6f, 3.4f), (-5.7f, 8.6f, 6.2f, 5.6f, 4.2f), (5.7f, 8.6f, 6.2f, 5.6f, 6.6f), (-5.7f, 16.6f, 6.2f, 5.6f, 3.6f),
            (5.7f, 16.6f, 6.2f, 5.6f, 6), (-5.7f, 24.6f, 6.2f, 5.6f, 4.8f), (0, 33, 13, 5, 6.4f),
            // coração da cidade
            (-5.7f, .6f, 6.2f, 5.6f, 5), (5.7f, .6f, 6.2f, 5.6f, 5), (-5.7f, 8.6f, 6.2f, 5.6f, 3.2f), (-5.7f, 31.4f, 6.2f, 4, 4.6f), (4.6f, 33.6f, 9, 2.4f, 3.4f), (5.7f, 8.6f, 6.2f, 5.6f, 4.4f),
            (-5.7f, 16.6f, 6.2f, 5.6f, 6.4f), (0, 24.6f, 11, 6, 2.6f), (6.6f, 18, 4, 4, 3), (0, 24.6f, 4, 4, 6.4f)
        };

        /// <summary>Até onde vai cada região, na ordem do número.</summary>
        static readonly float[] Ends = { 0, 0, 29.6f, 30.4f, 30.4f, 37.4f, 36.6f, 36.6f };
        const float Half = 9.4f, South = -7.2f;

        sealed class Vizinho
        {
            public Pessoa Who;
            public Vector3 Home;
            public float Until, Phase;
            public bool Child, Still;
            public Transform Hat;
        }

        readonly Camera camera;
        readonly Transform root;
        readonly Efeitos effects;
        readonly List<Vizinho> people = new List<Vizinho>();
        readonly Dictionary<int, GameObject> works = new Dictionary<int, GameObject>();
        readonly Dictionary<int, float> risesAt = new Dictionary<int, float>();
        Transform scene;
        System.Random rng;
        Progress progress;
        Cachorro dog;
        Rect view;
        float openedAt, nextSpark, partyUntil;
        bool night;
        Mark focus;
        float focusAt;

        /// <summary>Os filmes acontecem sempre à noite, para as luzes aparecerem.</summary>
        public bool Evening;
        public Action<string> Sound = _ => { };
        public bool Open { get; private set; }
        public Region Region { get; private set; }
        /// <summary>A fase usada para desenhar: a real, ou uma anterior na foto do antes.</summary>
        public int Won { get; private set; }
        static float Now => Time.unscaledTime;

        public Distrito(Camera camera)
        {
            this.camera = camera;
            root = new GameObject("Distrito").transform;
            effects = new Efeitos(root, camera);
            root.gameObject.SetActive(false);
        }

        /// <summary>seen: até que fase o jogador já tinha visto; as obras que mudaram depois disso surgem animadas.</summary>
        public void Show(Progress progress, Region region, int won, int seen, Rect area)
        {
            Hide();
            this.progress = progress;
            Region = region;
            Won = won;
            Open = true;
            root.gameObject.SetActive(true);
            openedAt = Now;
            partyUntil = 0;
            rng = new System.Random(region.No * 31 + 5);
            scene = new GameObject("cena").transform;
            scene.SetParent(root, false);
            Pessoa.Ground = _ => 0;
            night = Refugio.Sky(camera, Evening ? 3 : progress.PickOpen(Pick.Clock) ? progress.Style(Pick.Clock) : 1);
            BuildGround();
            int fresh = 0;
            foreach (var m in region.Marks)
            {
                int stage = Progress.WorkStage(m, won);
                works[m.No] = Raise(m, stage);
                if (Progress.WorkStage(m, seen) < stage) risesAt[m.No] = Now + .7f + fresh++ * .5f;
            }
            foreach (int no in risesAt.Keys) works[no].transform.localScale = Vector3.zero;
            Found(won);
            if (won >= region.From) Populate();
            Fit(area);
        }

        public void Hide()
        {
            Open = false;
            effects.Clear();
            people.Clear();
            works.Clear();
            risesAt.Clear();
            dog = null;
            focus = null;
            EndFilm();
            if (scene != null)
            {
                // As malhas montadas aqui são só desta visita; sem isto, cada troca de região deixaria memória para trás.
                foreach (var mesh in own) UnityEngine.Object.Destroy(mesh);
                own.Clear();
                foreach (var paint in paints) UnityEngine.Object.Destroy(paint);
                paints.Clear();
                UnityEngine.Object.Destroy(scene.gameObject);
            }
            scene = null;
            root.gameObject.SetActive(false);
        }

        readonly List<Mesh> own = new List<Mesh>();
        readonly List<Material> paints = new List<Material>();

        // ---------------------------------------------------------------- chão

        void Floor(string texture, Color tone, float scale, float x, float z, float w, float h, float y, Transform parent = null)
        {
            var m = Modelos.Material("Chao", Modelos.Texture("M/Cenario/" + texture + "_Diffuse"), tone);
            paints.Add(m);
            m.SetFloat("_Escala", scale);
            var go = Modelos.Object("piso", Modelos.Quad, m, parent != null ? parent : scene, false);
            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localScale = new Vector3(w, 1, h);
        }

        GameObject Prop(string path, float x, float z, float yaw, float size = 1, Transform parent = null, Color? tint = null)
        {
            Material skin = Modelos.Skin(path);
            if (tint != null) { skin = new Material(skin) { color = tint.Value }; paints.Add(skin); }
            var go = Modelos.Object(path, Modelos.Load(path), skin, parent != null ? parent : scene);
            go.transform.localPosition = new Vector3(x, 0, z);
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.transform.localScale = Vector3.one * size;
            return go;
        }

        GameObject Solid(string name, Malha mesh, Transform parent = null, bool shadow = true)
        {
            var built = mesh.Build();
            own.Add(built);
            return Modelos.Object(name, built, Malha.Tint(Color.white), parent != null ? parent : scene, shadow);
        }

        Renderer Glow(float x, float z, float size, Color color, Transform parent = null)
        {
            var r = Modelos.Mark("brilho", color, parent != null ? parent : scene, x, .08f, z, size, size, 2).GetComponent<Renderer>();
            paints.Add(r.sharedMaterial);
            return r;
        }

        float Roll(float from, float to) => Mathf.Lerp(from, to, (float)rng.NextDouble());
        bool Done(int no) => Progress.WorkStage(Regions.Marks[no], Won) == Progress.Ready;

        /// <summary>A cor da luz escolhida na Central Elétrica vale para toda a cidade.</summary>
        Color LampColor(int i)
        {
            int style = progress.PickOpen(Pick.Light) ? progress.Style(Pick.Light) : 1;
            return style == 2 ? Malha.Fixed(1.9f, 2.1f, 2.4f) : style == 3 ? new[] { Malha.Fixed(2.4f, .5f, .35f), Malha.Fixed(.5f, 2.1f, .6f), Malha.Fixed(.5f, .9f, 2.5f), Malha.Fixed(2.4f, 1.9f, .5f) }[i % 4] : Malha.Fixed(2.3f, 1.8f, 1f);
        }

        void BuildGround()
        {
            float end = Ends[Region.No], middle = (South + end) / 2, deep = end - South;
            bool open = Won >= Region.From;
            var grass = Region.No == 4 ? ("gravelly_sand", new Color(.86f, .86f, .78f)) : Region.No == 3 ? ("concrete_floor_worn_001", new Color(.86f, .84f, .80f)) : Region.No >= 6 ? ("concrete_pavement", new Color(.92f, .92f, .90f)) : ("grass_path_2", new Color(1, .97f, .84f));
            Floor("leafy_grass", new Color(.76f, .86f, .64f), .16f, 0, middle, 150, 150, 0);
            Floor(grass.Item1, grass.Item2, .16f, 0, middle, Half * 2, deep, .02f);
            Floor("asphalt_02", new Color(.62f, .62f, .64f), .16f, 0, South - 3.2f, 150, 3.8f, .025f);
            bool paved = Won >= Region.From + 4;
            Floor(paved ? Region.No == 7 ? "cobblestone_floor_04" : "concrete_pavers" : "gravelly_sand", paved ? new Color(1.2f, 1.16f, 1.08f) : new Color(1.02f, .94f, .8f), .2f, 0, middle - 1, 3.3f, deep + 2, .03f);
            for (float z = 4.9f; z < end - 6; z += 8) Floor(paved ? "concrete_pavers" : "gravelly_sand", new Color(1.1f, 1.06f, .98f), .2f, 0, z, Half * 1.9f, 1.5f, .028f);

            string[] trees = Region.No == 4 ? new[] { "pinheiro", "pinheiro" } : new[] { "pinheiro", "bordo" };
            for (float z = South; z < end + 2; z += 5.2f)
                foreach (int side in new[] { -1, 1 })
                    Prop("Cenario/" + trees[rng.Next(2)], side * (Half + Roll(1.5f, 3)), z + Roll(-1, 1), Roll(0, 360), Roll(.65f, .95f));
            for (float x = -Half; x <= Half; x += 4.4f) Prop("Cenario/" + trees[rng.Next(2)], x, end + Roll(1.8f, 3.2f), Roll(0, 360), Roll(.7f, 1));

            // O muro da região e a entrada. Antes de abrir, só a estrada fechada.
            var m = new Malha();
            var wall = Region.No == 2 ? Malha.Fixed(.86f, .80f, .68f) : Region.No == 3 ? Malha.Fixed(.56f, .34f, .25f) : Region.No == 4 ? Malha.Fixed(.42f, .46f, .36f) : Malha.Fixed(.68f, .70f, .72f);
            float high = Region.No == 2 ? .8f : Region.No >= 6 ? 1.9f : 1.3f;
            for (float x = 2.6f; x < Half; x += 1.7f) foreach (int s in new[] { -1, 1 }) m.Box(new Vector3(s * (x + .8f), high / 2, South), new Vector3(1.62f, high, .3f), wall * Roll(.94f, 1.05f));
            for (float z = South; z < end; z += 2.1f) foreach (int s in new[] { -1, 1 }) m.Box(new Vector3(s * Half, high / 2, z + 1), new Vector3(.3f, high, 2), wall * Roll(.94f, 1.05f));
            foreach (int s in new[] { -1, 1 })
            {
                m.Box(new Vector3(s * 2.2f, 1.5f, South), new Vector3(.55f, 3, .55f), wall * .9f);
                m.Round(new Vector3(s * 2.2f, 3.2f, South), Vector3.one * .55f, .26f, open ? LampColor(0) : Malha.Fixed(.3f, .3f, .3f));
            }
            if (!open) for (int i = 0; i < 3; i++) m.Box(new Vector3(0, .5f + i * .55f, South), new Vector3(4, .28f, .12f), Malha.Fixed(.6f, .42f, .25f), Quaternion.Euler(0, 0, i * 5 - 5));
            Solid("muro", m);
            if (!open) { Prop("Cenario/barreira", -1.2f, South - 1.2f, 8, .8f); Prop("Cenario/barreira", 1.3f, South - 1.2f, -6, .8f); }

            Lamps(end, open);
        }

        void Lamps(float end, bool open)
        {
            // Os postes acendem aos poucos, conforme a região avança.
            float part = progress == null ? 0 : Mathf.Clamp01((Won - Region.From + 1) / (float)(Region.To - Region.From + 1));
            var m = new Malha();
            int i = 0, all = Mathf.CeilToInt((end - South - 2) / 6.4f) * 2;
            for (float z = South + 2; z < end - 1; z += 6.4f)
                foreach (int s in new[] { -1, 1 })
                {
                    bool lit = open && i < Mathf.CeilToInt(part * all + .5f);
                    m.Box(new Vector3(s * 1.95f, 1.35f, z), new Vector3(.12f, 2.7f, .12f), Malha.Fixed(.16f, .18f, .2f));
                    m.Round(new Vector3(s * 1.95f, 2.8f, z), Vector3.one * .4f, .2f, lit ? LampColor(i) : Malha.Fixed(.34f, .36f, .38f));
                    if (lit) Glow(s * 1.95f, z, night ? 5.6f : 2.2f, new Color(1, .8f, .46f, night ? .42f : .12f));
                    i++;
                }
            Solid("postes", m);
        }

        /// <summary>Os objetos recuperados a cada dez fases ficam à vista, junto do muro.</summary>
        void Found(int won)
        {
            var m = new Malha();
            int n = 0;
            for (int level = Region.From; level <= Mathf.Min(won, Region.To); level++)
            {
                if (!Regions.NewsAt(level, out var kind, out _) || kind != Regions.NewsKind.Object) continue;
                var at = new Vector3(-Half + .9f, 0, -3.4f + n * 5.6f);
                m.Box(at + Vector3.up * .3f, new Vector3(.9f, .6f, .9f), Malha.Fixed(.46f, .31f, .19f));
                m.Box(at + Vector3.up * .62f, new Vector3(1, .08f, 1), Malha.Fixed(.58f, .41f, .26f));
                m.Round(at + Vector3.up * .95f, new Vector3(.5f, .55f, .5f), .2f, new[] { Malha.Fixed(.95f, .7f, .2f), Malha.Fixed(.25f, .55f, .8f), Malha.Fixed(.8f, .3f, .25f) }[n % 3]);
                n++;
            }
            if (n > 0) Solid("achados", m);
        }

        // ---------------------------------------------------------------- moradores

        Vizinho Add(string model, Vector3 at, bool child = false)
        {
            var p = new Pessoa(model, false, scene, people.Count * 5 + 2, true, child) { RestYaw = Roll(140, 220), Speed = 1.4f };
            p.Place(at);
            var v = new Vizinho { Who = p, Home = at, Phase = Roll(0, 6), Until = Now + Roll(0, 3), Child = child };
            people.Add(v);
            return v;
        }

        /// <summary>Poucas pessoas representam todas: o número cresce com a região e tem limite.</summary>
        void Populate()
        {
            bool web = Application.platform == RuntimePlatform.WebGLPlayer;
            int open = 0;
            foreach (var m in Region.Marks) if (Done(m.No)) open++;
            int most = Mathf.Min(web ? 8 : 10, 2 + open);
            for (int i = 0; i < most && Region.Marks.Length > 0; i++)
            {
                var mark = Region.Marks[i % Mathf.Max(1, open)];
                var p = Places[mark.No];
                float side = Mathf.Abs(p.x) < 1 ? (i % 2 == 0 ? -1.1f : 1.1f) : Mathf.Sign(p.x) * 2.2f;
                Add(Modelos.Survivors[(i * 3 + Region.No) % Modelos.Survivors.Length], new Vector3(side, 0, p.z - p.d / 2 + Roll(-.8f, .6f)), Region.No == 2 && i % 3 == 2 || Region.No == 7 && i % 4 == 2);
            }
            // Quem conta as histórias da região fica perto da sua primeira obra.
            var met = new HashSet<Voice>();
            foreach (var m in Region.Marks)
            {
                if (!Done(m.No) || m.Voice == Voice.Max || (int)m.Voice < 6 && !progress.Met((Resident)m.Voice) || !met.Add(m.Voice)) continue;
                if ((int)m.Voice < 6) continue; // os seis primeiros moram no primeiro assentamento
                var p = Places[m.No];
                AddVoice(m.Voice, new Vector3(Mathf.Abs(p.x) < 1 ? 2.2f : Mathf.Sign(p.x) * 2.7f, 0, p.z - p.d / 2 - .2f));
            }
            if (Region.No == 7 && Done(41) && progress.Met(Resident.Max)) { dog = new Cachorro(scene); dog.Place(new Vector3(-4, 0, 6.4f)); }
        }

        void Live(Vizinho v, float now)
        {
            var p = v.Who;
            if (v.Still || p.Moving || now < v.Until) return;
            v.Until = now + UnityEngine.Random.Range(v.Child ? .6f : 3f, v.Child ? 2f : 8f);
            p.Speed = v.Child ? 3.2f : 1.4f;
            p.Target = v.Home + new Vector3(UnityEngine.Random.Range(-1f, 1f), 0, UnityEngine.Random.Range(-1.6f, 1.6f));
            p.Target = new Vector3(Mathf.Clamp(p.Target.x, -2.6f, 2.6f), 0, p.Target.z);
        }

        // ---------------------------------------------------------------- câmera e toque

        public void Fit(Rect area)
        {
            view = area;
            if (!Open || area.width < 10) return;
            if (film != null) { var f = Places[film.Mark.No]; Frame(new Vector3(0, 0, f.z + film.Look), 12, film.Deep, area); return; }
            if (focus != null) { var p = Places[focus.No]; Frame(new Vector3(p.x, 0, p.z), Mathf.Max(p.w, 7.5f) + 1, p.d + 4.5f, area); return; }
            float end = Ends[Region.No];
            Frame(new Vector3(0, 0, (South + end) / 2), Half * 2 + 1.6f, end - South + 2.4f, area);
        }

        void Frame(Vector3 center, float w, float d, Rect area)
        {
            var rotation = Quaternion.Euler(52, 0, 0);
            camera.transform.rotation = rotation;
            var corners = new[] { center + new Vector3(-w / 2, 0, -d / 2), center + new Vector3(w / 2, 0, -d / 2), center + new Vector3(-w / 2, 0, d / 2), center + new Vector3(w / 2, 0, d / 2) };
            float distance = 90;
            var look = center;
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

        /// <summary>Aproxima de uma obra, ou volta a mostrar a região inteira com null.</summary>
        public void Focus(Mark mark, Rect area)
        {
            focus = mark;
            focusAt = Now;
            Fit(area);
        }

        public Vector2 Screen2(Vector3 p) => camera.WorldToScreenPoint(p);
        public Vector3 Top(Mark m) { var p = Places[m.No]; return new Vector3(p.x, p.top * (Progress.WorkStage(m, Won) > 3 ? 1 : .35f), p.z); }
        public Vector3 Head(int person) => people[person].Who.Position + Vector3.up * (people[person].Child ? 1.6f : 2.5f);
        public bool Child(int person) => people[person].Child;

        public (int person, Mark mark) Pick2(Vector2 screen)
        {
            float unit = Vector2.Distance(Screen2(Vector3.zero), Screen2(Vector3.right)), best = unit * .9f;
            int who = -1;
            for (int i = 0; i < people.Count; i++)
            {
                float d = Vector2.Distance(screen, Screen2(people[i].Who.Position + Vector3.up));
                if (d < best) { best = d; who = i; }
            }
            if (who >= 0) return (who, null);
            Mark hit = null;
            best = 1;
            foreach (var m in Region.Marks)
            {
                var p = Places[m.No];
                float d = Vector2.Distance(screen, Screen2(new Vector3(p.x, p.top * .3f, p.z))) / (unit * Mathf.Max(p.w, p.d) * .52f);
                if (d < best) { best = d; hit = m; }
            }
            return (-1, hit);
        }

        // ---------------------------------------------------------------- quadro a quadro

        /// <summary>Festa pequena em cima de uma obra que acabou de mudar.</summary>
        public void Sparkle(Mark m) { var p = Places[m.No]; effects.Burst(new Vector3(p.x, p.top, p.z), 30, new Color(1, .7f, .2f), 5.5f); Sound("obra"); }

        public void Party(float seconds) => partyUntil = Now + seconds;

        public void Update()
        {
            if (!Open) return;
            float now = Now, dt = Mathf.Min(.05f, Time.unscaledDeltaTime);
            foreach (var pair in risesAt)
            {
                var go = works[pair.Key].transform;
                float t = now - pair.Value;
                if (t < 0) continue;
                var p = Places[pair.Key];
                if (go.localScale == Vector3.zero) { Sound("obra"); effects.Dust(new Vector3(p.x, .4f, p.z), 16, new Color(.8f, .72f, .6f, .6f), 2.6f); }
                if (t > 1.1f) { go.localScale = Vector3.one; continue; }
                float e = t / 1.1f, up = 1 - Mathf.Exp(-6 * e) * Mathf.Cos(e * 11);
                go.localScale = new Vector3(Mathf.Lerp(.7f, 1, e * 3), Mathf.Max(.02f, up), Mathf.Lerp(.7f, 1, e * 3));
                if (e > .5f && e - dt / 1.1f <= .5f) effects.Burst(new Vector3(p.x, p.top, p.z), 18, new Color(1, .6f, .15f), 5.5f);
            }
            foreach (var v in people) { if (film == null) Live(v, now); v.Who.Update(dt); }
            dog?.Update(dt);
            UpdateFilm(now, dt);
            Animate(now);
            if (now < partyUntil && now > nextSpark)
            {
                nextSpark = now + .55f;
                float end = Ends[Region.No];
                effects.Burst(new Vector3(UnityEngine.Random.Range(-7f, 7f), 5.5f, UnityEngine.Random.Range(4f, end - 3)), 20,
                    new[] { new Color(1, .35f, .2f), new Color(.3f, .7f, 1), new Color(.5f, 1, .4f), new Color(1, .5f, .9f) }[UnityEngine.Random.Range(0, 4)], 6);
            }
            effects.Update(now);
        }

        public void LateUpdate()
        {
            if (!Open) return;
            float dt = Mathf.Min(.05f, Time.unscaledDeltaTime);
            foreach (var v in people)
            {
                v.Who.LateUpdate(dt);
                if (v.Hat == null) continue;
                v.Hat.position = v.Who.HeadTop;
                v.Hat.rotation = Quaternion.Euler(0, v.Who.Yaw, 0);
                v.Hat.localScale = Vector3.one * 1.14f;
            }
        }
    }
}
