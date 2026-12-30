using System;
using System.Collections.Generic;
using FugaLotada.Core;
using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>
    /// O estacionamento em 3D. As regras mudam na hora (GameState); aqui os carros dirigem, as pessoas
    /// embarcam e a horda caminha até alcançar esse estado.
    /// </summary>
    sealed class Cenario
    {
        public static readonly Color[] Colors =
        {
            new Color(0.86f, 0.13f, 0.11f), new Color(0.10f, 0.36f, 0.90f), new Color(0.10f, 0.62f, 0.22f),
            new Color(0.98f, 0.76f, 0.08f), new Color(0.52f, 0.20f, 0.78f), new Color(0.98f, 0.45f, 0.06f)
        };
        static readonly Color Unknown = new Color(.55f, .57f, .6f);

        const float C = 2.2f;                       // lado de uma casa do estacionamento
        const float RoadZ = 2f, BayZ = 7.15f, QueueZ = 12.1f, QueueStep = 1.17f;
        const float WalkTime = .55f;
        const int VisiblePeople = 14;

        sealed class Parked
        {
            public Veiculo Vehicle;
            public Rota Route;
            public float Start, Arrive, Leave = float.MaxValue;
            public int Spot, Side, Filled;
            public bool LeftSound;
            public readonly List<float> Boardings = new List<float>();
        }

        sealed class Boarding { public Pessoa Person; public int Index; public Parked Car; public float Start; public bool Running; }
        sealed class Hunter { public Pessoa Zombie; public Vector3 From, To; public Pessoa Prey; public float Bite; }
        sealed class Guard { public Pessoa Zombie; public Car Car; public float Released = -1; }
        sealed class Wave { public GameObject Go; public float Start; }

        readonly Transform root = new GameObject("Cenario").transform;
        readonly Camera camera;
        readonly Light sun;
        Transform ground;
        readonly Dictionary<int, Veiculo> lot = new Dictionary<int, Veiculo>();
        readonly Dictionary<int, Parked> parked = new Dictionary<int, Parked>();
        readonly List<Boarding> boardings = new List<Boarding>();
        readonly Dictionary<int, Pessoa> queue = new Dictionary<int, Pessoa>();
        readonly List<Pessoa>[] freePeople = new List<Pessoa>[Modelos.Survivors.Length];
        readonly List<Pessoa> people = new List<Pessoa>();
        readonly List<Hunter> horde = new List<Hunter>();
        readonly List<Guard> guards = new List<Guard>();
        readonly List<Wave> waves = new List<Wave>();
        readonly List<Pessoa> victims = new List<Pessoa>();
        GameState game;
        int slotsDrawn;
        float busyUntil, danger, lastGroan, attackStart = -1, shakeUntil;
        int shakingCar = -1;
        float shakeStart;
        Vector3 cameraRest;
        Rect view;

        public Action<string> Sound = _ => { };

        static float Now => Time.unscaledTime;
        public bool Attacking => attackStart >= 0;
        bool AttackOver => Attacking && Now - attackStart > 4.2f;
        public bool Busy => Now < busyUntil || (game != null && game.Status == GameStatus.LostHorde && !AttackOver);
        /// <summary>Quanto a horda já andou, de 0 (longe) a 1 (chegou).</summary>
        public float Danger => danger;

        public Cenario()
        {
            for (int i = 0; i < freePeople.Length; i++) freePeople[i] = new List<Pessoa>();
            camera = Camera.main;
            camera.orthographic = false;
            camera.fieldOfView = 24;
            camera.nearClipPlane = 5;
            camera.farClipPlane = 260;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.allowHDR = false;
            sun = UnityEngine.Object.FindAnyObjectByType<Light>();
            if (sun == null) sun = new GameObject("Sol", typeof(Light)).GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .72f;
            sun.shadowBias = .04f;
            sun.shadowNormalBias = .3f;
            sun.transform.rotation = Quaternion.Euler(52, -38, 0);
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
            QualitySettings.shadowDistance = 170;
            QualitySettings.shadowCascades = 1;
            QualitySettings.shadowProjection = ShadowProjection.CloseFit;
            QualitySettings.antiAliasing = 4;
            QualitySettings.skinWeights = SkinWeights.TwoBones;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        }

        // ---------------------------------------------------------------- montagem

        /// <summary>Desenha o estado atual sem animar (fase nova ou desfazer).</summary>
        public void Reset(GameState state)
        {
            bool newLevel = game == null || game.Level != state.Level;
            game = state;
            boardings.Clear();
            attackStart = -1;
            busyUntil = 0;
            shakingCar = -1;
            foreach (var p in parked.Values) UnityEngine.Object.Destroy(p.Vehicle.Go);
            parked.Clear();
            foreach (var v in lot.Values) UnityEngine.Object.Destroy(v.Go);
            lot.Clear();
            foreach (var w in waves) UnityEngine.Object.Destroy(w.Go);
            waves.Clear();
            foreach (var p in people) Release(p);
            queue.Clear();
            victims.Clear();

            if (newLevel || slotsDrawn != game.SlotCount) BuildGround();
            if (newLevel) { BuildHorde(); Light(); }

            foreach (var car in game.Level.Cars)
            {
                if (game.HasLeft(car.Id)) continue;
                var v = new Veiculo(car, root);
                v.Place(LotPosition(car), (int)car.Facing * 90);
                lot[car.Id] = v;
            }
            for (int i = 0; i < game.Slots.Count; i++)
            {
                var slot = game.Slots[i];
                parked[slot.CarId] = new Parked
                {
                    Vehicle = new Veiculo(game.Level.Cars[slot.CarId], root), Spot = i, Filled = slot.Filled, Arrive = -10, Start = -11
                };
            }
            foreach (var g in guards) UnityEngine.Object.Destroy(g.Zombie.Go);
            guards.Clear();
            foreach (var car in game.Level.Cars)
                if (game.HasZombie(car.Id) && !game.HasLeft(car.Id))
                {
                    var z = new Pessoa(Modelos.Zombies[car.Id % Modelos.Zombies.Length], true, root, car.Id) { RestYaw = 180 };
                    var v = lot[car.Id];
                    // Em cima do capô (carro) ou do teto (van e ônibus), na ponta da frente.
                    z.Place(LotPosition(car) + Forward(car) * (v.Length / 2 - .75f)
                        + Vector3.up * (car.Capacity >= 6 ? v.Height * .93f : .95f));
                    z.Reaching = true;
                    guards.Add(new Guard { Zombie = z, Car = car });
                }

            danger = TargetDanger;
            foreach (var h in horde) h.Zombie.Place(HordePosition(h));
            RefreshQueue(true);
            Fit(view);
        }

        float TargetDanger => game.Level.HordeLimit == 0 ? 0 : Mathf.Clamp01((float)game.Horde / game.Level.HordeLimit);

        void Light()
        {
            int n = game.Level.Number;
            float dark = n >= LevelGenerator.NightFrom ? 1 : game.Level.HiddenQueue ? .6f : 0;
            sun.color = Color.Lerp(new Color(1, .93f, .80f), new Color(.66f, .75f, 1), dark);
            sun.intensity = Mathf.Lerp(1.25f, 1f, dark);
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(.50f, .55f, .62f), new Color(.34f, .39f, .52f), dark);
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(.40f, .39f, .38f), new Color(.28f, .31f, .40f), dark);
            RenderSettings.ambientGroundColor = new Color(.16f, .15f, .14f);
            camera.backgroundColor = Color.Lerp(new Color(.16f, .17f, .18f), new Color(.05f, .06f, .09f), dark);
        }

        float HalfWidth => game.Level.Width * C / 2;
        float Bottom => -game.Level.Height * C;
        float SideRoad => HalfWidth + 2f;
        float BayX(int spot) => (spot - (game.SlotCount - 1) / 2f) * BayStep;
        float BayStep => game.SlotCount >= 5 ? 2.75f : 3.1f;

        static Vector3 Forward(Car car) => Quaternion.Euler(0, (int)car.Facing * 90, 0) * Vector3.forward;

        Vector3 LotPosition(Car car)
        {
            float x = 0, y = 0;
            foreach (var c in car.Cells()) { x += c.X; y += c.Y; }
            x /= car.Length;
            y /= car.Length;
            return new Vector3((x - (game.Level.Width - 1) / 2f) * C, 0, -(y + .5f) * C);
        }

        void BuildGround()
        {
            slotsDrawn = game.SlotCount;
            if (ground != null) UnityEngine.Object.Destroy(ground.gameObject);
            ground = new GameObject("Chao").transform;
            ground.SetParent(root, false);
            var asphalt = Modelos.Texture("M/Cenario/asphalt_02_Diffuse");
            var paving = Modelos.Texture("M/Cenario/concrete_pavement_Diffuse");
            float w = HalfWidth, b = Bottom, r = SideRoad + 1.8f;

            Plane(asphalt, new Color(.62f, .62f, .64f), 0, 0, 90, 110, 0, .16f);
            // Pátio com vagas pintadas.
            Plane(asphalt, new Color(1.02f, 1f, .97f), 0, b / 2, w * 2, -b, .012f, .2f);
            var line = new Color(.92f, .92f, .88f, .30f);
            for (int i = 1; i < game.Level.Width; i++) Line(-w + i * C, b / 2, .07f, -b - .5f, line);
            for (int i = 2; i < game.Level.Height; i += 2) Line(0, -i * C, w * 2 - .4f, .07f, line);
            var edge = new Color(.95f, .95f, .9f, .8f);
            Line(0, 0, w * 2, .13f, edge); Line(0, b, w * 2, .13f, edge);
            Line(-w, b / 2, .13f, -b, edge); Line(w, b / 2, .13f, -b, edge);

            // Ruas em volta, com faixa tracejada amarela.
            var yellow = new Color(.98f, .75f, .15f, .85f);
            for (float x = -30; x <= 30; x += 2.4f) Line(x, RoadZ, 1.2f, .12f, yellow);
            for (float x = -SideRoad; x <= SideRoad; x += 2.4f) Line(x, b - 2, 1.2f, .12f, yellow);
            for (float z = b - .5f; z < 0; z += 2.4f) { Line(-SideRoad, z, .12f, 1.2f, yellow); Line(SideRoad, z, .12f, 1.2f, yellow); }

            // Vagas de embarque.
            for (int i = 0; i < game.SlotCount; i++)
                Line(BayX(i), BayZ, BayStep - .1f, 6.5f, new Color(.12f, .42f, .30f, .55f));
            for (int i = 0; i <= game.SlotCount; i++)
                Line(BayX(i) - BayStep / 2, BayZ, .14f, 6.7f, new Color(1, 1, 1, .9f));

            // Calçada da fila e canteiros laterais.
            Block(paving, new Color(.95f, .94f, .92f), 0, 12.15f, 70, 3.1f, .14f, .22f);
            float side = 20;
            Block(paving, new Color(.70f, .72f, .68f), -r - side / 2, (b - 4) / 2 - .1f, side, -b + 4.2f, .14f, .22f);
            Block(paving, new Color(.70f, .72f, .68f), r + side / 2, (b - 4) / 2 - .1f, side, -b + 4.2f, .14f, .22f);
            Block(paving, new Color(.70f, .72f, .68f), 0, b - 4 - 10, 70, 20, .14f, .22f);
            for (float x = -30; x <= 30; x += 3.2f) Line(x, 18.2f, 1.7f, .13f, new Color(1, 1, 1, .55f));

            // Objetos de rua.
            for (float z = b + 1; z < -2; z += 2.6f)
            {
                Prop("barreira", -r - .75f, z, 90); Prop("barreira", r + .75f, z, 90);
            }
            for (float x = -r + 1; x < r; x += 2.6f) Prop("barreira", x, b - 4.7f, 0);
            Prop("carro_coberto", -BayX(game.SlotCount - 1) - BayStep / 2 - 2.6f, BayZ, 8);
            Prop("lixeira", BayX(game.SlotCount - 1) + BayStep / 2 + 1f, 9.4f, 30);
            Prop("lixeira", BayX(game.SlotCount - 1) + BayStep / 2 + 1.7f, 9.1f, 100);
            Prop("hidrante", -9.4f, 11.2f, 0);
            Prop("pneu", BayX(game.SlotCount - 1) + BayStep / 2 + 1.2f, 5.2f, 0);
            Prop("pneu", BayX(game.SlotCount - 1) + BayStep / 2 + 1.7f, 5.7f, 40);
            Prop("barreira", -4.6f, 21.6f, 12); Prop("barreira", 5.2f, 21.2f, -9); Prop("barreira", 7.1f, 21.5f, 4);
        }

        void Plane(Texture2D t, Color c, float x, float z, float w, float h, float y, float scale)
        {
            var m = Modelos.Material("Chao", t, c);
            m.SetFloat("_Escala", scale);
            var go = Modelos.Object("piso", Modelos.Quad, m, ground, false);
            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localScale = new Vector3(w, 1, h);
        }

        void Block(Texture2D t, Color c, float x, float z, float w, float h, float height, float scale)
        {
            var m = Modelos.Material("Chao", t, c);
            m.SetFloat("_Escala", scale);
            var go = Modelos.Object("calcada", Modelos.Box, m, ground);
            go.transform.localPosition = new Vector3(x, 0, z);
            go.transform.localScale = new Vector3(w, height, h);
        }

        void Line(float x, float z, float w, float h, Color c)
        {
            var go = Modelos.Object("faixa", Modelos.Quad, Modelos.Material("Marca", Texture2D.whiteTexture, c), ground, false);
            go.GetComponent<Renderer>().sharedMaterial.renderQueue = 2990;
            go.transform.localPosition = new Vector3(x, .03f, z);
            go.transform.localScale = new Vector3(w, 1, h);
        }

        void Prop(string name, float x, float z, float yaw)
        {
            var go = Modelos.Object(name, Modelos.Load("Cenario/" + name),
                Modelos.Material("Objeto", Modelos.Texture("M/Cenario/" + name), Color.white), ground);
            go.transform.localPosition = new Vector3(x, 0, z);
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        }

        // ---------------------------------------------------------------- câmera

        /// <summary>Enquadra a fase na área livre da tela (em pixels, origem embaixo).</summary>
        public void Fit(Rect area)
        {
            view = area;
            if (game == null || area.width < 10) return;
            var rotation = Quaternion.Euler(61, 0, 0);
            camera.transform.rotation = rotation;
            float side = Mathf.Max(SideRoad + 1.5f, 7.6f), top = game.Level.HordeLimit > 0 ? 19.2f : 14.6f, bottom = Bottom - 3.9f;
            var corners = new[] { new Vector3(-side, 0, bottom), new Vector3(side, 0, bottom), new Vector3(-side, 0, 11), new Vector3(side, 0, 11), new Vector3(0, 0, top) };
            float distance = 90;
            var look = new Vector3(0, 0, (top + bottom) / 2);
            for (int i = 0; i < 40; i++)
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
                look.z += ((y0 + y1) / 2 - area.center.y) * unit / Mathf.Sin(61 * Mathf.Deg2Rad);
                look.x += ((x0 + x1) / 2 - area.center.x) * unit;
            }
            cameraRest = camera.transform.position;
        }

        public Vector2 Screen2(Vector3 p) => camera.WorldToScreenPoint(p);

        public Vector3 CarTop(int id)
        {
            var car = game.Level.Cars[id];
            if (lot.TryGetValue(id, out var v)) return v.Go.transform.localPosition + Vector3.up * v.Height;
            if (parked.TryGetValue(id, out var p)) return p.Vehicle.Go.transform.localPosition + Vector3.up * p.Vehicle.Height;
            return LotPosition(car);
        }

        /// <summary>Carro do estacionamento sob o ponto da tela, ou -1.</summary>
        public int Pick(Vector2 screen)
        {
            var ray = camera.ScreenPointToRay(screen);
            int best = -1;
            float bestScore = .75f;
            foreach (var pair in lot)
            {
                // Testa no meio da altura do veículo, que é onde o dedo parece encostar.
                float t = (pair.Value.Height * .6f - ray.origin.y) / ray.direction.y;
                var local = pair.Value.Go.transform.InverseTransformPoint(ray.origin + ray.direction * t);
                float score = Mathf.Max(Mathf.Abs(local.x) / 2.2f, Mathf.Abs(local.z) / (pair.Value.Length + .5f));
                if (score < bestScore) { bestScore = score; best = pair.Key; }
            }
            return best;
        }

        // ---------------------------------------------------------------- jogadas

        public void Honk(int id, bool noise)
        {
            shakingCar = id;
            shakeStart = Now;
            if (noise) MakeWave(CarTop(id));
        }

        void MakeWave(Vector3 at)
        {
            for (int i = 0; i < 3; i++)
            {
                var go = Modelos.Mark("onda", new Color(1, .55f, .2f, 0), root, at.x, 2.8f, at.z, 1, 1);
                waves.Add(new Wave { Go = go, Start = Now + i * .16f });
            }
        }

        /// <summary>Anima a última jogada. arrived = carro que saiu do estacionamento, ou -1.</summary>
        public void Animate(int arrived)
        {
            float start = Mathf.Max(Now, 0);
            if (arrived >= 0)
            {
                var v = lot[arrived];
                lot.Remove(arrived);
                int spot = FreeSpot();
                var route = new Rota(RouteToBay(v.Car, spot), 1.7f);
                float time = Mathf.Clamp(route.Length / 34f, .6f, 1.25f);
                parked[arrived] = new Parked { Vehicle = v, Route = route, Spot = spot, Start = Now, Arrive = Now + time };
                start += time;
            }

            int count = game.LastBoardings.Count;
            float gap = Mathf.Min(.13f, 1.7f / Mathf.Max(1, count));
            for (int i = 0; i < count; i++)
            {
                var car = parked[game.LastBoardings[i]];
                boardings.Add(new Boarding { Index = game.Boarded - count + i, Car = car, Start = start + i * gap });
                car.Boardings.Add(start + i * gap + WalkTime);
            }
            foreach (var id in game.LastDepartures)
            {
                var car = parked[id];
                car.Leave = (car.Boardings.Count > 0 ? car.Boardings[car.Boardings.Count - 1] : start) + .12f;
                car.Side = BayX(car.Spot) >= 0 ? 1 : -1;
            }
            busyUntil = start + (count == 0 ? .1f : count * gap + WalkTime + (game.LastDepartures.Count > 0 ? .9f : .15f));
            if (arrived >= 0 && !game.LastBoardings.Contains(arrived) && game.Status != GameStatus.Won)
                waitingNoise = (start, arrived);
        }

        (float at, int car) waitingNoise = (-1, -1);

        int FreeSpot()
        {
            for (int spot = 0; ; spot++)
            {
                bool taken = false;
                foreach (var p in parked.Values)
                    if (p.Spot == spot && p.Leave == float.MaxValue) taken = true;
                if (!taken) return spot;
            }
        }

        List<Vector3> RouteToBay(Car car, int spot)
        {
            var from = LotPosition(car);
            float side = SideRoad, bottom = Bottom - 2, bay = BayX(spot);
            var path = new List<Vector3> { from };
            switch (car.Facing)
            {
                case Direction.Up: path.Add(new Vector3(from.x, 0, RoadZ)); break;
                case Direction.Right: path.Add(new Vector3(side, 0, from.z)); path.Add(new Vector3(side, 0, RoadZ)); break;
                case Direction.Left: path.Add(new Vector3(-side, 0, from.z)); path.Add(new Vector3(-side, 0, RoadZ)); break;
                default:
                    float s = from.x + bay * .01f >= 0 ? side : -side;
                    path.Add(new Vector3(from.x, 0, bottom));
                    path.Add(new Vector3(s, 0, bottom));
                    path.Add(new Vector3(s, 0, RoadZ));
                    break;
            }
            path.Add(new Vector3(bay, 0, RoadZ));
            path.Add(new Vector3(bay, 0, BayZ));
            return path;
        }

        // ---------------------------------------------------------------- pessoas

        Pessoa Take(int index)
        {
            int model = index * 5 % Modelos.Survivors.Length;
            Pessoa p;
            if (freePeople[model].Count > 0)
            {
                p = freePeople[model][freePeople[model].Count - 1];
                freePeople[model].RemoveAt(freePeople[model].Count - 1);
            }
            else
            {
                p = new Pessoa(Modelos.Survivors[model], false, root, index);
                people.Add(p);
            }
            Dress(p, index);
            return p;
        }

        void Release(Pessoa p)
        {
            p.Go.SetActive(false);
            for (int i = 0; i < Modelos.Survivors.Length; i++)
                if (Modelos.Survivors[i] == p.Go.name && !freePeople[i].Contains(p)) freePeople[i].Add(p);
        }

        void Dress(Pessoa p, int index)
        {
            bool hidden = game.Level.HiddenQueue && index >= FirstWaiting + game.Level.VisibleQueue;
            int color = game.ColorAt(index);
            p.Paint(hidden ? Unknown : Colors[color], hidden ? "s6" : "s" + color);
        }

        int FirstWaiting
        {
            get
            {
                int pending = 0;
                foreach (var b in boardings) if (!b.Running) pending++;
                return game.Boarded - pending;
            }
        }

        static Vector3 QueuePosition(int place) => new Vector3((place - (VisiblePeople - 1) / 2f) * QueueStep, .14f, QueueZ + (place % 2) * .5f);

        void RefreshQueue(bool instant)
        {
            int first = FirstWaiting;
            for (int i = 0; i < VisiblePeople && first + i < game.QueueLength; i++)
            {
                int index = first + i;
                if (!queue.TryGetValue(index, out var p))
                {
                    queue[index] = p = Take(index);
                    p.RestYaw = 180 + (index * 53 % 50 - 25);
                    p.Place(instant ? QueuePosition(i) : QueuePosition(VisiblePeople + 1 + i % 3));
                }
                Dress(p, index);
                p.Target = QueuePosition(i);
                p.Speed = Mathf.Max(5, (p.Target - p.Position).magnitude * 2.4f);
            }
        }

        // ---------------------------------------------------------------- horda

        void BuildHorde()
        {
            foreach (var h in horde) UnityEngine.Object.Destroy(h.Zombie.Go);
            horde.Clear();
            if (game.Level.HordeLimit == 0) return;
            // Chegam pelos fundos, pelas esquinas e pelos dois lados da calçada.
            var starts = new[]
            {
                new Vector3(-2.2f, 0, 18.3f), new Vector3(9.6f, 0, 16.8f), new Vector3(-9.6f, 0, 17f), new Vector3(2.6f, 0, 18.9f),
                new Vector3(-13f, .14f, 12.6f), new Vector3(13f, .14f, 12.2f), new Vector3(6f, 0, 18.4f), new Vector3(-6f, 0, 18.8f),
                new Vector3(12.4f, 0, 19), new Vector3(-12.6f, 0, 19.4f), new Vector3(.2f, 0, 23.5f), new Vector3(-15.5f, .14f, 11.6f), new Vector3(15.5f, .14f, 13)
            };
            int count = Mathf.Min(starts.Length, 9 + game.Level.Number / 12);
            for (int i = 0; i < count; i++)
            {
                var z = new Pessoa(Modelos.Zombies[(i + game.Level.Number) % Modelos.Zombies.Length], true, root, i * 3 + 1);
                var to = new Vector3(Mathf.Clamp(starts[i].x * .62f, -9.3f, 9.3f), 0, QueueZ + 1.5f + (i % 3) * .35f);
                if (Mathf.Abs(starts[i].x) > 13) to = new Vector3(Mathf.Sign(starts[i].x) * (9.1f + i % 2 * .8f), .14f, starts[i].z);
                horde.Add(new Hunter { Zombie = z, From = starts[i], To = to });
            }
        }

        Vector3 HordePosition(Hunter h) => Vector3.Lerp(h.From, h.To, danger * .97f);

        void StartAttack()
        {
            attackStart = Now;
            shakeUntil = Now + 1.2f;
            Sound("ataque");
            foreach (var p in queue.Values) if (p.Go.activeSelf) victims.Add(p);
            // Uns ficam paralisados, outros tentam correr.
            for (int i = 0; i < victims.Count; i++)
            {
                if (i % 3 == 0) continue;
                victims[i].Target = victims[i].Position + new Vector3((i % 2 == 0 ? 1 : -1) * (1.5f + i % 4), 0, -(i % 3) * .5f);
                victims[i].Speed = 4.2f;
            }
        }

        void UpdateAttack(float dt)
        {
            foreach (var h in horde)
            {
                var z = h.Zombie;
                if (h.Prey == null || (h.Prey.Dead && Now > h.Bite + .5f))
                {
                    h.Prey = null;
                    float best = float.MaxValue;
                    foreach (var v in victims)
                    {
                        if (v.Dead) continue;
                        float d = (v.Position - z.Position).sqrMagnitude;
                        foreach (var other in horde) if (other != h && other.Prey == v) d += 30;
                        if (d < best) { best = d; h.Prey = v; }
                    }
                    h.Bite = float.MaxValue;
                }
                if (h.Prey == null) { z.Target = z.Position; z.Reaching = false; continue; }

                var gap = h.Prey.Position - z.Position;
                z.Speed = 5.2f;
                if (gap.magnitude > .8f) { z.Target = h.Prey.Position - gap.normalized * .7f; z.Reaching = gap.magnitude < 2.5f; }
                else
                {
                    z.Target = z.Position;
                    z.RestYaw = Mathf.Atan2(gap.x, gap.z) * Mathf.Rad2Deg;
                    z.Reaching = true;
                    h.Prey.Target = h.Prey.Position;
                    if (h.Bite == float.MaxValue) h.Bite = Now + .3f;
                    if (Now > h.Bite && !h.Prey.Dead) { h.Prey.Die(); Sound("mordida"); }
                }
            }
        }

        // ---------------------------------------------------------------- quadro a quadro

        public void Update()
        {
            if (game == null) return;
            float now = Now, dt = Mathf.Min(.05f, Time.unscaledDeltaTime);

            UpdateLot(now);
            UpdateParked(now);
            UpdateBoardings(now);
            if (!Attacking) RefreshQueue(false);
            UpdateHorde(now, dt);

            for (int i = waves.Count - 1; i >= 0; i--)
            {
                float t = (now - waves[i].Start) / .7f;
                if (t > 1) { UnityEngine.Object.Destroy(waves[i].Go); waves.RemoveAt(i); continue; }
                if (t < 0) continue;
                waves[i].Go.transform.localScale = Vector3.one * Mathf.Lerp(1.5f, 9, t);
                waves[i].Go.GetComponent<Renderer>().sharedMaterial.color = new Color(1, .55f, .2f, (1 - t) * .9f);
            }
            if (waitingNoise.at > 0 && now > waitingNoise.at)
            {
                if (parked.ContainsKey(waitingNoise.car) && game.Level.HordeLimit > 0) { MakeWave(CarTop(waitingNoise.car)); Sound("espera"); }
                waitingNoise = (-1, -1);
            }

            foreach (var p in people) p.Update(dt);
            foreach (var h in horde) h.Zombie.Update(dt);
            foreach (var g in guards) g.Zombie.Update(dt);
            float shake = Mathf.Max(0, shakeUntil - now) * .12f;
            // No ataque, a câmera se aproxima da fila.
            float zoom = Attacking ? Mathf.SmoothStep(0, 1, (now - attackStart) / .9f) : 0;
            var forward = camera.transform.forward;
            float far = -cameraRest.y / forward.y;
            var near = new Vector3(0, 0, QueueZ - 1.5f) - forward * far * .72f;
            camera.transform.position = Vector3.Lerp(cameraRest, near, zoom) + new Vector3(Mathf.Sin(now * 47), 0, Mathf.Cos(now * 53)) * shake;
        }

        public void LateUpdate()
        {
            float dt = Mathf.Min(.05f, Time.unscaledDeltaTime);
            foreach (var p in people) p.LateUpdate(dt);
            foreach (var h in horde) h.Zombie.LateUpdate(dt);
            foreach (var g in guards) g.Zombie.LateUpdate(dt);
        }

        void UpdateLot(float now)
        {
            foreach (var pair in lot)
            {
                var v = pair.Value;
                var car = v.Car;
                bool mystery = car.Mystery && !game.IsExitClear(car.Id);
                v.Paint(mystery ? Unknown : Colors[car.Color], mystery, game.IsLocked(car.Id) ? .42f : 1);
                v.Fill(0, Color.white);
                var p = LotPosition(car);
                float t = now - shakeStart;
                if (car.Id == shakingCar && t < .35f)
                    p += Forward(car) * (Mathf.Sin(t * 45) * .13f * (1 - t / .35f));
                v.Place(p, (int)car.Facing * 90);
            }
            for (int i = guards.Count - 1; i >= 0; i--)
            {
                var g = guards[i];
                if (g.Released < 0 && !game.HasZombie(g.Car.Id)) { g.Released = now; g.Zombie.Die(); Sound("zumbi"); }
                if (g.Released >= 0 && now > g.Released + .9f) { UnityEngine.Object.Destroy(g.Zombie.Go); guards.RemoveAt(i); }
            }
        }

        void UpdateParked(float now)
        {
            List<int> gone = null;
            foreach (var pair in parked)
            {
                var p = pair.Value;
                var bay = new Vector3(BayX(p.Spot), 0, BayZ);
                float yaw = 0;
                var at = bay;
                if (now < p.Arrive)
                {
                    float t = Mathf.InverseLerp(p.Start, p.Arrive, now);
                    t = Mathf.Lerp(t, t * t * (3 - 2 * t), .8f);
                    at = p.Route.At(t * p.Route.Length, out yaw);
                }
                else if (now > p.Leave)
                {
                    // Dá ré até a rua e arranca para fora da tela.
                    float t = (now - p.Leave) / .45f;
                    if (t < 1)
                    {
                        float e = t * t * (3 - 2 * t);
                        at = Vector3.Lerp(bay, new Vector3(bay.x - p.Side * 1.6f * e * e, 0, RoadZ), e);
                        yaw = p.Side * 90 * e * e;
                    }
                    else
                    {
                        float u = now - p.Leave - .45f;
                        yaw = p.Side * 90;
                        at = new Vector3(bay.x - p.Side * 1.6f + p.Side * (4 * u + 34 * u * u), 0, RoadZ);
                        if (u > 1.1f) (gone = gone ?? new List<int>()).Add(pair.Key);
                    }
                }
                int inside = p.Filled;
                float bump = 0;
                foreach (var b in p.Boardings)
                {
                    if (b <= now) inside++;
                    if (now >= b && now - b < .12f) bump = .05f;
                }
                at.y = -bump;
                p.Vehicle.Place(at, yaw);
                p.Vehicle.Paint(Colors[p.Vehicle.Car.Color], false, 1);
                p.Vehicle.Fill(inside, Colors[p.Vehicle.Car.Color]);
                if (!p.LeftSound && now > p.Leave) { p.LeftSound = true; Sound("partida"); }
            }
            if (gone == null) return;
            foreach (var id in gone) { UnityEngine.Object.Destroy(parked[id].Vehicle.Go); parked.Remove(id); }
        }

        void UpdateBoardings(float now)
        {
            for (int i = boardings.Count - 1; i >= 0; i--)
            {
                var b = boardings[i];
                if (now < b.Start) continue;
                var door = new Vector3(BayX(b.Car.Spot) + (b.Index % 2 == 0 ? -1.15f : 1.15f), 0, BayZ + .6f);
                if (!b.Running)
                {
                    b.Running = true;
                    if (!queue.TryGetValue(b.Index, out b.Person))
                    {
                        b.Person = Take(b.Index);
                        b.Person.Place(QueuePosition(VisiblePeople));
                    }
                    queue.Remove(b.Index);
                    b.Person.Speed = Mathf.Max(6, Vector3.Distance(b.Person.Position, door) / WalkTime);
                    b.Person.Target = door;
                }
                if (now < b.Start + WalkTime) continue;
                Release(b.Person);
                boardings.RemoveAt(i);
                Sound("porta");
            }
        }

        void UpdateHorde(float now, float dt)
        {
            if (horde.Count == 0) return;
            if (Attacking) { UpdateAttack(dt); return; }
            float target = TargetDanger;
            bool wait = now < waitingNoise.at; // só reage quando o barulho acontece
            if (danger < target && !wait)
            {
                if (now > lastGroan + 1.4f) { lastGroan = now; Sound("horda"); }
                danger = Mathf.MoveTowards(danger, target, dt * (target >= 1 ? .5f : .16f));
            }
            else if (danger > target) danger = target;
            foreach (var h in horde)
            {
                var p = HordePosition(h);
                h.Zombie.Target = p;
                h.Zombie.Speed = target >= 1 ? 3.2f : 1.5f;
                h.Zombie.RestYaw = Mathf.Atan2(-p.x * .6f, QueueZ - p.z - .5f) * Mathf.Rad2Deg;
            }
            if (game.Status == GameStatus.LostHorde && danger >= 1 && now >= busyUntil) StartAttack();
        }
    }
}
