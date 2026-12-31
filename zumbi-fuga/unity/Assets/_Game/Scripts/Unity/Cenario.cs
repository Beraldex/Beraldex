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
    sealed partial class Cenario
    {
        public static readonly Color[] Colors =
        {
            new Color(0.86f, 0.13f, 0.11f), new Color(0.10f, 0.36f, 0.90f), new Color(0.10f, 0.62f, 0.22f),
            new Color(0.98f, 0.76f, 0.08f), new Color(0.52f, 0.20f, 0.78f), new Color(0.98f, 0.45f, 0.06f)
        };
        static readonly Color Unknown = new Color(.55f, .57f, .6f);

        const float C = 2.2f;                       // lado de uma casa do estacionamento
        const float RoadZ = 1.9f, BayZ = 7.5f, QueueZ = 12.45f, QueueStep = 1.17f;
        const float WalkTime = .55f;
        const int VisiblePeople = 14;

        sealed class Parked
        {
            public Veiculo Vehicle;
            public Rota Route;
            public float Start, Arrive, Leave = float.MaxValue;
            public int Spot, Side, Filled;
            public bool LeftSound, Started;
            public float HitAt = -9;
            public readonly List<float> Boardings = new List<float>();
        }

        sealed class Boarding { public Pessoa Person; public int Index; public Parked Car; public float Start; public bool Running; }
        sealed class Hunter { public Pessoa Zombie; public Rota Path; public float Phase; public Pessoa Prey; public float Bite; }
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
        readonly Efeitos effects;
        float busyUntil, lastBoarding, pushUntil, flashAt = -9, flareAt = -9, blockedAt = -9, danger, lastGroan, attackStart = -1, shakeUntil;
        int shakingCar = -1, blockingCar = -1;
        float shakeStart;
        Vector3 cameraRest;
        Rect view;

        public Action<string> Sound = _ => { };
        /// <summary>Quantos zumbis os carros já atropelaram nesta partida.</summary>
        public int RunOver { get; private set; }

        static float Now => Time.unscaledTime;
        public bool Attacking => attackStart >= 0;
        bool AttackOver => Attacking && Now - attackStart > 4.2f;
        public bool Busy => Now < busyUntil || (game != null && game.Status == GameStatus.LostHorde && !AttackOver);
        /// <summary>Quanto a horda já andou, de 0 (longe) a 1 (chegou).</summary>
        public float Danger => danger;
        /// <summary>0 sem perigo; 1 faltam dois barulhos para o ataque; 2 falta só um.</summary>
        public int Alert => game == null || game.Level.HordeLimit == 0 || game.Status == GameStatus.Won ? 0
            : game.NoiseLeft <= 1 ? 2 : game.NoiseLeft == 2 && game.Horde > 0 ? 1 : 0;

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
            // O navegador do celular aguenta menos que o jogo instalado.
            QualitySettings.shadowResolution = Application.platform == RuntimePlatform.WebGLPlayer ? ShadowResolution.High : ShadowResolution.VeryHigh;
            QualitySettings.shadowDistance = 170;
            QualitySettings.shadowCascades = 1;
            QualitySettings.shadowProjection = ShadowProjection.CloseFit;
            QualitySettings.antiAliasing = 4;
            Ritmo.Start(sun);
            QualitySettings.skinWeights = SkinWeights.TwoBones;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            effects = new Efeitos(root, camera);
            Pessoa.Ground = GroundAt;
        }

        /// <summary>Liga ou desliga o estacionamento enquanto o refúgio usa a câmera.</summary>
        public void Show(bool on)
        {
            root.gameObject.SetActive(on);
            if (!on || game == null) return;
            Pessoa.Ground = GroundAt;
            Light();
            Fit(view);
        }

        public Camera Camera => camera;

        // ---------------------------------------------------------------- montagem

        /// <summary>Desenha o estado atual sem animar (fase nova ou desfazer).</summary>
        public void Reset(GameState state)
        {
            bool newLevel = game == null || game.Level != state.Level;
            game = state;
            boardings.Clear();
            attackStart = -1;
            busyUntil = 0;
            lastBoarding = 0;
            shakingCar = blockingCar = -1;
            waitingNoise = (-1, -1);
            effects.Clear();
            foreach (var p in parked.Values) UnityEngine.Object.Destroy(p.Vehicle.Go);
            parked.Clear();
            foreach (var v in lot.Values) UnityEngine.Object.Destroy(v.Go);
            lot.Clear();
            foreach (var w in waves) UnityEngine.Object.Destroy(w.Go);
            waves.Clear();
            foreach (var p in people) Release(p);
            queue.Clear();
            victims.Clear();

            if (newLevel) RunOver = 0;
            if (newLevel || slotsDrawn != game.SlotCount) BuildGround();
            else { BuildGate(); BuildClosedSlot(); }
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
                    Vehicle = new Veiculo(game.Level.Cars[slot.CarId], root), Spot = SpotOf(i), Filled = slot.Filled, Arrive = -10, Start = -11, Started = true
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
            foreach (var h in horde)
            {
                var at = HordePosition(h);
                // Na fase nova, eles chegam andando de fora da tela.
                h.Zombie.Place(newLevel ? at - h.Path.StartDirection * 5 : at);
                h.Zombie.Target = at;
            }
            RefreshQueue(true);
            Fit(view);
        }

        float TargetDanger => game.Level.HordeLimit == 0 ? 0 : Mathf.Clamp01((float)game.Horde / game.Level.HordeLimit);

        float HalfWidth => game.Level.Width * C / 2;
        float Bottom => -game.Level.Height * C;
        float SideRoad => HalfWidth + 2f;
        float BayX(int spot) => (spot - (game.SlotCount - 1) / 2f) * BayStep;
        float BayStep => game.SlotCount >= 7 ? 2.35f : game.SlotCount == 6 ? 2.6f : game.SlotCount == 5 ? 2.75f : 3.1f;

        /// <summary>Vaga da posição i da lista, pulando a interditada.</summary>
        int SpotOf(int i) => game.SlotClosed && i >= game.Level.Slots - 1 ? i + 1 : i;

        static Vector3 Forward(Car car) => Quaternion.Euler(0, (int)car.Facing * 90, 0) * Vector3.forward;

        Vector3 LotPosition(Car car)
        {
            float x = 0, y = 0;
            foreach (var c in car.Cells()) { x += c.X; y += c.Y; }
            x /= car.Length;
            y /= car.Length;
            return new Vector3((x - (game.Level.Width - 1) / 2f) * C, 0, -(y + .5f) * C);
        }

        // ---------------------------------------------------------------- câmera

        /// <summary>Enquadra a fase na área livre da tela (em pixels, origem embaixo).</summary>
        public void Fit(Rect area)
        {
            view = area;
            if (game == null || area.width < 10) return;
            var rotation = Quaternion.Euler(61, 0, 0);
            camera.transform.rotation = rotation;
            float side = Mathf.Max(SideRoad + 2.7f, 7.6f), top = game.Level.HordeLimit > 0 ? 19.4f : 14.9f, bottom = Bottom - 3.9f;
            var corners = new[] { new Vector3(-side, 0, bottom), new Vector3(side, 0, bottom), new Vector3(-side, 0, 11.3f), new Vector3(side, 0, 11.3f), new Vector3(0, 0, top) };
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

        /// <summary>O carro tenta sair, buzina e mostra quem está no caminho.</summary>
        public void Honk(int id, bool noise, int blocker = -1)
        {
            shakingCar = id;
            shakeStart = Now;
            shakeReach = .13f;
            blockingCar = blocker;
            if (noise) MakeWave(CarTop(id));
            if (blocker < 0) return;

            blockedAt = Now;
            var car = game.Level.Cars[id];
            var from = LotPosition(car) + Forward(car) * (car.Length * C / 2);
            float gap = float.MaxValue;
            foreach (var c in game.Level.Cars[blocker].Cells())
            {
                var cell = new Vector3((c.X - (game.Level.Width - 1) / 2f) * C, 0, -(c.Y + .5f) * C);
                float d = Vector3.Dot(cell - from, Forward(car)) - C / 2;
                if (d > -.5f) gap = Mathf.Min(gap, d);
            }
            // Anda até quase encostar em quem bloqueia; as setas mostram por onde ele sairia.
            shakeReach = Mathf.Clamp(gap + .12f, .22f, .9f);
            int arrows = Mathf.Clamp(Mathf.RoundToInt((gap + 1.6f) / .85f), 2, 9);
            for (int i = 0; i < arrows; i++)
                effects.Add("seta", from + Forward(car) * (.35f + i * .85f) + Vector3.up * 2.75f, Vector3.zero, new Color(1, .35f, .25f, .95f),
                    1.1f, .95f, 1, 0, i * .06f, (int)car.Facing * 90);
        }

        float shakeReach = .13f;

        /// <summary>O caminho do carro até sair do estacionamento ou até quem o bloqueia. Só olha: não buzina nem gasta nada.</summary>
        public List<Vector3> Path(int id)
        {
            var car = game.Level.Cars[id];
            var from = LotPosition(car) + Forward(car) * (car.Length * C / 2);
            int blocker = game.Blocker(id);
            var path = new List<Vector3>();
            float wide = game.Level.Width * C / 2, deep = game.Level.Height * C;
            for (int i = 0; i < 24; i++)
            {
                var p = from + Forward(car) * (C * .5f * (i + .5f));
                if (Mathf.Abs(p.x) > wide + C * .6f || p.z > C * .6f || p.z < -deep - C * .6f) break;
                if (blocker >= 0)
                    foreach (var c in game.Level.Cars[blocker].Cells())
                        if (Vector3.Distance(p, new Vector3((c.X - (game.Level.Width - 1) / 2f) * C, 0, -(c.Y + .5f) * C)) < C * .55f) return path;
                path.Add(p + Vector3.up * 1.2f);
            }
            return path;
        }

        /// <summary>Mostra na cena o efeito de um item.</summary>
        public void UseItem(Item item)
        {
            if (item == Item.Flare)
            {
                flareAt = Now;
                Sound("sinalizador");
                // Sobe da calçada, estoura no fundo e fica queimando vermelho.
                for (int i = 0; i < 12; i++)
                    effects.Add("brilho", Vector3.Lerp(new Vector3(0, 1, QueueZ), FlareSpot, i / 11f) + Vector3.up * Mathf.Sin(i / 11f * Mathf.PI) * 3, Vector3.up * .4f,
                        new Color(1, .45f, .25f, .9f), .5f, .9f, .4f, 0, i * .03f);
                for (int i = 0; i < 26; i++)
                    effects.Add("brilho", FlareSpot, new Vector3(UnityEngine.Random.Range(-.8f, .8f), UnityEngine.Random.Range(1f, 2.4f), 0),
                        i % 3 == 0 ? new Color(1, .85f, .5f, .9f) : new Color(1, .16f, .10f, .7f), .9f, 1.3f, 2.6f, 0, .4f + i * .09f);
            }
            else if (item == Item.Barricade)
            {
                Sound("barricada");
                for (int i = 0; i < 7; i++) effects.Dust(new Vector3((i - 3) * 2.75f, .3f, QueueZ + 2.3f), 3, new Color(.75f, .68f, .55f, .5f), 1.1f);
            }
            else
            {
                Sound("extintor");
                foreach (var g in guards)
                    for (int i = 0; i < 9; i++)
                        effects.Dust(g.Zombie.Position + Vector3.up * .8f, 1, new Color(.95f, .97f, 1, .75f), 1.5f);
            }
        }

        static readonly Vector3 FlareSpot = new Vector3(1.5f, .4f, 18.6f);

        /// <summary>O alarme de um carro disparou.</summary>
        public void Alarm(int id)
        {
            shakingCar = id;
            shakeStart = Now;
            shakeReach = .13f;
            MakeWave(CarTop(id));
            Sound("alarme");
        }

        /// <summary>Comemora o combo no carro que acabou de estacionar.</summary>
        public void Celebrate(int carId, int combo)
        {
            if (!parked.TryGetValue(carId, out var p)) return;
            effects.Burst(p.Vehicle.Go.transform.localPosition + Vector3.up * 2.2f, 8 + combo * 5, Colors[p.Vehicle.Car.Color], 4.5f + Mathf.Min(combo, 7) * .5f);
        }

        /// <summary>Há uma vaga em que o carro pode entrar sem encontrar outro ainda lá.</summary>
        public bool BayFree
        {
            get
            {
                for (int spot = 0; spot < game.SlotCount; spot++) if (FreeAt(spot) < Now + .35f) return true;
                return false;
            }
        }

        /// <summary>Quando a vaga fica vazia de verdade, contando quem ainda está embarcando ou saindo.</summary>
        float FreeAt(int spot)
        {
            // Depois que um carro sai, a interdição já pode ter acabado nas regras; aqui vale a vaga desenhada.
            if (game.SlotClosed && spot == game.Level.Slots - 1) return float.MaxValue;
            float at = 0;
            foreach (var p in parked.Values)
                if (p.Spot == spot) at = Mathf.Max(at, p.Leave == float.MaxValue ? float.MaxValue : p.Leave + BackTime);
            return at;
        }

        /// <summary>A barricada segurou o barulho: os zumbis empurram os sacos.</summary>
        public void Push() { pushUntil = Now + .9f; Sound("horda"); }

        void MakeWave(Vector3 at)
        {
            for (int i = 0; i < 3; i++)
            {
                var go = Modelos.Mark("onda", new Color(1, .55f, .2f, 0), root, at.x, 2.8f, at.z, 1, 1);
                waves.Add(new Wave { Go = go, Start = Now + i * .16f });
            }
        }

        /// <summary>Anima a última jogada. arrived = carro que saiu do estacionamento, ou -1. Retorna quando ele chega.</summary>
        public float Animate(int arrived)
        {
            float now = Now, arrive = now;
            if (arrived >= 0)
            {
                var v = lot[arrived];
                lot.Remove(arrived);
                int spot = 0;
                for (int i = 1; i < game.SlotCount; i++) if (FreeAt(i) < FreeAt(spot) - .01f) spot = i;
                var route = new Rota(RouteToBay(v.Car, spot), 1.7f);
                float time = Mathf.Clamp(route.Length / 34f, .6f, 1.25f);
                var p = new Parked { Vehicle = v, Route = route, Spot = spot };
                // Espera o menor tempo que evita bater em quem está passando ou saindo da vaga.
                // Vale também para quem ainda vai sair das vagas depois que ele estacionar.
                Delay(p, 6, d => { p.Start = now + d; p.Arrive = p.Start + time; }, () => (now, Mathf.Max(p.Arrive + .1f, LastExit)));
                parked[arrived] = p;
                arrive = p.Arrive;
            }

            int count = game.LastBoardings.Count;
            float gap = Mathf.Min(.13f, 1.7f / Mathf.Max(1, count));
            float at = Mathf.Max(arrived >= 0 && count > 0 && game.LastBoardings[0] == arrived ? arrive : now, lastBoarding);
            for (int i = 0; i < count; i++)
            {
                var car = parked[game.LastBoardings[i]];
                at = Mathf.Max(at, car.Arrive); // ninguém entra antes de o carro parar
                boardings.Add(new Boarding { Index = game.Boarded - count + i, Car = car, Start = at });
                car.Boardings.Add(at + WalkTime);
                at += gap;
            }
            lastBoarding = at;
            float end = Mathf.Max(arrive, count > 0 ? at + WalkTime + .15f : now);
            foreach (var id in game.LastDepartures)
            {
                var car = parked[id];
                float ready = (car.Boardings.Count > 0 ? car.Boardings[car.Boardings.Count - 1] : now) + .12f;
                car.Side = BayX(car.Spot) >= 0 ? 1 : -1;
                Delay(car, 6, d => car.Leave = ready + d, () => (ready, car.Leave + 1.45f));
                end = Mathf.Max(end, car.Leave + .8f);
            }
            busyUntil = Mathf.Max(busyUntil, end + .1f);
            if (arrived >= 0 && !game.LastBoardings.Contains(arrived) && game.Status != GameStatus.Won)
                waitingNoise = (arrive, arrived);
            return arrive;
        }

        /// <summary>Quando o último carro que já tem hora de partir some da tela.</summary>
        float LastExit
        {
            get
            {
                float at = 0;
                foreach (var p in parked.Values) if (p.Leave < float.MaxValue) at = Mathf.Max(at, p.Leave + 1.45f);
                return at;
            }
        }

        /// <summary>Testa atrasos crescentes até o trajeto não cruzar com o de nenhum outro carro.</summary>
        void Delay(Parked car, float most, Action<float> set, Func<(float from, float to)> span)
        {
            float best = 0;
            int fewest = int.MaxValue;
            for (float d = 0; d <= most; d += .1f)
            {
                set(d);
                var (from, to) = span();
                int hits = 0;
                for (float t = from; t < to && hits < fewest; t += .015f)
                {
                    var at = Pose(car, t, out float yaw);
                    foreach (var other in parked.Values)
                    {
                        if (other == car) continue;
                        var place = Pose(other, t, out float turn);
                        if (Touch(car.Vehicle, at, yaw, other.Vehicle, place, turn, 1)) hits++;
                    }
                }
                if (hits < fewest) { fewest = hits; best = d; }
                if (hits == 0) break;
            }
            set(best);
        }

        /// <summary>Os dois veículos se encostam? Cada um vale por três círculos ao longo do comprimento.</summary>
        static bool Touch(Veiculo a, Vector3 pa, float ya, Veiculo b, Vector3 pb, float yb, float radius = .92f)
        {
            pa.y = pb.y = 0;
            float reach = (a.Length + b.Length) / 2 + 2 * (radius - .92f);
            if ((pa - pb).sqrMagnitude > reach * reach) return false;
            Vector3 fa = Quaternion.Euler(0, ya, 0) * Vector3.forward * (a.Length / 2 - .92f), fb = Quaternion.Euler(0, yb, 0) * Vector3.forward * (b.Length / 2 - .92f);
            for (int i = -1; i <= 1; i++)
                for (int j = -1; j <= 1; j++)
                    if ((pa + fa * i - pb - fb * j).sqrMagnitude < 4 * radius * radius) return true;
            return false;
        }

        /// <summary>Quantos pares de carros fora do estacionamento estão encostados agora (usado nos testes).</summary>
        public int Overlaps
        {
            get
            {
                int n = 0;
                var all = new List<Parked>(parked.Values);
                for (int i = 0; i < all.Count; i++)
                    for (int j = 0; j < i; j++)
                    {
                        Transform a = all[i].Vehicle.Go.transform, b = all[j].Vehicle.Go.transform;
                        if (Touch(all[i].Vehicle, a.localPosition, a.localEulerAngles.y, all[j].Vehicle, b.localPosition, b.localEulerAngles.y)) n++;
                    }
                return n;
            }
        }

        (float at, int car) waitingNoise = (-1, -1);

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
            p.Paint(hidden ? Unknown : Colors[color], hidden ? "s6" : Veiculo.Symbols ? "s" + color : null);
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

        /// <summary>Cabeça de quem está neste lugar da fila, se já dá para ver.</summary>
        public Vector3? InLine(int index) => queue.TryGetValue(index, out var p) && p.Go.activeSelf ? p.Position + Vector3.up * 2.3f : (Vector3?)null;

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
                p.Worried = Alert > 0;
                p.Speed = Mathf.Max(5, (p.Target - p.Position).magnitude * 2.4f);
            }
        }

        // ---------------------------------------------------------------- horda

        void BuildHorde()
        {
            foreach (var h in horde) UnityEngine.Object.Destroy(h.Zombie.Go);
            horde.Clear();
            if (game.Level.HordeLimit == 0) return;
            float bays = BayStep * game.SlotCount / 2 + 1.2f, low = Bottom - 3.3f;
            int number = game.Level.Number, count = Mathf.Min(14, 9 + number / 12), pattern = number % 4;
            for (int i = 0; i < count; i++)
            {
                // Alguns andam pelo meio da rua, no caminho dos carros.
                float street = Mathf.Max(SideRoad + .7f + i % 3 * .6f, bays);
                var z = new Pessoa(Modelos.Zombies[(i + number) % Modelos.Zombies.Length], true, root, i * 3 + 1);
                horde.Add(new Hunter { Zombie = z, Path = new Rota(Approach(i, pattern, street, low), 1.2f), Phase = i * 2.1f });
            }
        }

        /// <summary>De onde vem cada zumbi: fundos, calçada, ruas laterais ou de trás do estacionamento, conforme a fase.</summary>
        static Vector3[] Approach(int i, int pattern, float street, float low)
        {
            float spread = i * .618f % 1 * 2 - 1; // espalha de -1 a 1 sem repetir
            float side = i % 2 == 0 ? -1 : 1;
            var goal = new Vector3(spread * 8.6f, 0, QueueZ + 1.5f + i % 3 * .35f);
            var flank = new Vector3(side * (8.7f + i % 3 * .6f), .14f, QueueZ - .7f + i % 4 * .5f);
            // Os quatro primeiros vêm sempre dos fundos e da calçada; o resto varia.
            int way = i < 2 ? 0 : i < 4 ? 1 : pattern == 0 ? 2 + i % 2 : pattern == 1 ? (i % 3 == 0 ? 0 : 2) : pattern == 2 ? (i % 3 == 0 ? 1 : 3) : i % 4;
            switch (way)
            {
                case 0: return new[] { new Vector3(spread * 12, 0, 18.2f + i % 3 * .9f), goal };
                case 1: return new[] { new Vector3(side * (13.5f + i % 3), .14f, QueueZ + i % 2 * .8f), flank };
                case 2: return new[] { new Vector3(side * street, 0, low * (.35f + i % 4 * .18f)), new Vector3(side * street, 0, 9.75f), flank };
                default: return new[] { new Vector3(-side * (2 + i % 3 * 2), 0, low), new Vector3(side * street, 0, low), new Vector3(side * street, 0, 9.75f), flank };
            }
        }

        Vector3 HordePosition(Hunter h)
        {
            var p = h.Path.At(danger * .97f * h.Path.Length, out _);
            // Nunca ficam parados: rondam enquanto esperam o próximo barulho.
            float roam = Mathf.Clamp01(1.1f - danger) * .55f, t = Now * .45f + h.Phase;
            return p + new Vector3(Mathf.Sin(t), 0, Mathf.Cos(t * .8f) * .7f) * roam;
        }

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
                if (z.Fallen) continue;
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
                z.Slack = .05f;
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
            UpdateHits(now);
            UpdateObstacles(now);
            effects.Update(now);
            UpdateLight(now);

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
            foreach (var h in horde)
            {
                h.Zombie.Update(dt);
                if (h.Zombie.Landed) effects.Dust(h.Zombie.Position + Vector3.up * .2f, 5, new Color(.72f, .68f, .6f, .5f), 1.1f);
            }
            foreach (var g in guards) g.Zombie.Update(dt);
            float shake = Mathf.Max(0, shakeUntil - now) * .12f + Mathf.Max(0, .5f - (now - flashAt)) * .1f;
            // No ataque, a câmera se aproxima da fila.
            float zoom = Attacking ? Mathf.SmoothStep(0, 1, (now - attackStart) / .9f) : 0;
            var forward = camera.transform.forward;
            float far = -cameraRest.y / forward.y;
            var near = new Vector3(0, 0, QueueZ - 1.5f) - forward * far * .72f;
            camera.transform.position = Vector3.Lerp(cameraRest, near, zoom) + new Vector3(Mathf.Sin(now * 47), 0, Mathf.Cos(now * 53)) * shake;
        }

        void UpdateLight(float now)
        {
            int alert = Attacking ? 2 : Alert;
            siren = Mathf.MoveTowards(siren, alert == 0 ? 0 : alert == 1 ? .45f : 1, Time.unscaledDeltaTime * 1.5f);
            float turn = .55f + .45f * Mathf.Sin(now * (alert == 2 ? 7 : 4.5f));
            float bolt = Mathf.Clamp01(1 - (now - flashAt) / .5f), flare = Mathf.Clamp01(1 - (now - flareAt - .35f) / 2.4f);
            bolt = bolt > .55f && bolt < .75f ? .15f : bolt; // o clarão pisca duas vezes
            if (now < flareAt + .35f) flare = 0;
            ApplyLight(Mathf.Max(siren * turn, flare * .6f), bolt);
        }

        float siren;

        /// <summary>Raio e trovão que abafam o barulho.</summary>
        public void Lightning()
        {
            flashAt = Now;
            Sound("trovao");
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
                if (car.Id == blockingCar && now - blockedAt < 1.2f) v.Glow(new Color(1, .06f, .04f), .5f + .4f * Mathf.Sin((now - blockedAt) * 16));
                v.Fill(0, Color.white);
                var p = LotPosition(car);
                float t = now - shakeStart;
                if (car.Id == shakingCar && t < .35f)
                    p += Forward(car) * (shakeReach > .2f ? Mathf.Sin(t / .35f * Mathf.PI) * shakeReach : Mathf.Sin(t * 45) * shakeReach * (1 - t / .35f));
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
                var at = Pose(p, now, out float yaw);
                if (now > p.Leave + 1.7f) (gone = gone ?? new List<int>()).Add(pair.Key);
                if (!p.Started && now >= p.Start)
                {
                    p.Started = true;
                    effects.Dust(at - Quaternion.Euler(0, yaw, 0) * Vector3.forward * (p.Vehicle.Length / 2), 6, new Color(.8f, .78f, .74f, .45f), 1.2f);
                }
                int inside = p.Filled;
                float bump = 0;
                foreach (var b in p.Boardings)
                {
                    if (b <= now) inside++;
                    if (now >= b && now - b < .12f) bump = .05f;
                }
                // A pancada levanta a frente e balança a lataria.
                float hit = Mathf.Clamp01(1 - (now - p.HitAt) / .4f);
                at.y = -bump + Mathf.Sin(hit * Mathf.PI) * .16f;
                p.Vehicle.Place(at, yaw, Tilt(p, now) - hit * 5, Mathf.Sin((now - p.HitAt) * 34) * hit * 4);
                p.Vehicle.Paint(Colors[p.Vehicle.Car.Color], false, 1);
                p.Vehicle.Fill(inside, Colors[p.Vehicle.Car.Color]);
                if (!p.LeftSound && now > p.Leave) 
                {
                    p.LeftSound = true;
                    Sound("partida");
                    effects.Dust(at, 5, new Color(.8f, .78f, .74f, .4f), 1.3f);
                }
            }
            if (gone == null) return;
            foreach (var id in gone) { UnityEngine.Object.Destroy(parked[id].Vehicle.Go); parked.Remove(id); }
        }

        /// <summary>Onde o carro está em qualquer instante: chegando, parado na vaga ou indo embora.</summary>
        Vector3 Pose(Parked p, float time, out float yaw)
        {
            yaw = 0;
            var bay = new Vector3(BayX(p.Spot), 0, BayZ);
            if (time < p.Arrive)
            {
                float t = Mathf.InverseLerp(p.Start, p.Arrive, time);
                t = Mathf.Lerp(t, t * t * (3 - 2 * t), .8f);
                return p.Route.Along(t * p.Route.Length, Reach(p.Vehicle), out yaw);
            }
            if (time <= p.Leave) return bay;
            // Dá ré até a rua e arranca para fora da tela.
            float back = (time - p.Leave) / BackTime, reach = Reach(p.Vehicle);
            if (back < 1)
            {
                float e = back * back * (3 - 2 * back);
                // A ponta da frente só recua, sem sair da própria vaga; a de trás desvia para o lado quando chega à rua.
                const float Edge = .95f;
                float front = Mathf.Lerp(BayZ + reach, RoadZ, e), clear = Edge + 2 * reach;
                if (front >= clear) return new Vector3(bay.x, 0, front - reach);
                float rear = Mathf.Lerp(RoadZ, Edge, (front - RoadZ) / (clear - RoadZ));
                float cos = Mathf.Clamp01((front - rear) / (2 * reach)), sin = Mathf.Sqrt(1 - cos * cos);
                yaw = p.Side * Mathf.Acos(cos) * Mathf.Rad2Deg;
                return new Vector3(bay.x - p.Side * reach * sin, 0, front - reach * cos);
            }
            float u = time - p.Leave - BackTime;
            yaw = p.Side * 90;
            return new Vector3(bay.x - p.Side * reach + p.Side * (4 * u + 34 * u * u), 0, RoadZ);
        }

        const float BackTime = .55f;
        static float Reach(Veiculo v) => v.Length / 2 - .92f;

        /// <summary>A frente levanta na arrancada e abaixa na freada.</summary>
        static float Tilt(Parked p, float now)
        {
            if (now >= p.Start && now < p.Arrive) return -4.5f * Mathf.Cos(Mathf.InverseLerp(p.Start, p.Arrive, now) * Mathf.PI);
            if (now < p.Arrive + .25f && now >= p.Arrive) return 4.5f * (1 - (now - p.Arrive) / .25f);
            return now > p.Leave + BackTime ? -4 : 0;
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

        /// <summary>Carro em movimento atropela o zumbi que estiver na frente ou do lado.</summary>
        void UpdateHits(float now)
        {
            if (horde.Count == 0) return;
            foreach (var p in parked.Values)
            {
                bool moving = (now > p.Start && now < p.Arrive) || now > p.Leave;
                if (!moving) continue;
                var at = Pose(p, now, out float yaw);
                var speed = (at - Pose(p, now - .03f, out _)) / .03f;
                if (speed.magnitude < 4) continue;
                var turn = Quaternion.Euler(0, yaw, 0);
                foreach (var h in horde)
                {
                    var z = h.Zombie;
                    if (z.Flying) continue;
                    var gap = z.Position - at;
                    gap.y = 0;
                    var local = Quaternion.Inverse(turn) * gap;
                    if (Mathf.Abs(local.x) > 1.12f || Mathf.Abs(local.z) > p.Vehicle.Length / 2 + .35f) continue;

                    var ahead = speed.normalized;
                    var side = turn * Vector3.right * (local.x >= 0 ? 1 : -1);
                    // Nas ruas laterais e na de baixo, joga para fora do estacionamento; nunca em cima dos outros carros.
                    if (Mathf.Abs(ahead.z) > .7f && Mathf.Abs(at.x) > HalfWidth) side = Vector3.right * Mathf.Sign(at.x);
                    if (Mathf.Abs(ahead.x) > .7f && at.z < Bottom) side = Vector3.back;
                    float power = Mathf.Clamp(speed.magnitude * .3f, 3.5f, 8.5f);
                    var fly = (ahead + side * .55f).normalized * power;
                    float up = Mathf.Lerp(4.8f, 7.6f, (power - 3.5f) / 5), air = up / 11 * 1.5f;
                    // Cai sempre dentro da tela.
                    float edge = Mathf.Max(SideRoad, 6) + 2.1f;
                    fly.x = Mathf.Clamp(z.Position.x + fly.x * air, -edge, edge) - z.Position.x;
                    fly.x /= air;
                    z.Hit(new Vector3(fly.x, up, fly.z));
                    p.HitAt = now;
                    RunOver++;
                    shakeUntil = Mathf.Max(shakeUntil, now + .75f);
                    Sound("impacto");
                    Sound("dor");
                    var spot = (z.Position + at) / 2 + Vector3.up;
                    effects.Dust(spot, 7, new Color(.85f, .82f, .74f, .6f), 1.3f);
                    for (int i = 0; i < 6; i++)
                        effects.Add("estrela", spot + Vector3.up * .5f, (side * UnityEngine.Random.Range(-1f, 1.4f) + ahead * UnityEngine.Random.Range(.2f, 1) + Vector3.up * UnityEngine.Random.Range(.6f, 1.3f)) * 5,
                            new Color(1, .9f, .5f), .5f, .4f, .2f, 12);
                }
            }
        }

        /// <summary>Altura da calçada, dos terrenos em volta ou da rua.</summary>
        float GroundAt(Vector3 p)
        {
            if (game == null) return 0;
            if (p.z > QueueZ - 1.5f && p.z < QueueZ + 1.6f) return .14f;
            return (Mathf.Abs(p.x) > SideRoad + 2.6f && p.z < 0) || p.z < Bottom - 4 ? .14f : 0;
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
            else if (danger > target) danger = Mathf.MoveTowards(danger, target, dt * .45f); // o sinalizador os faz recuar
            foreach (var h in horde)
            {
                var p = HordePosition(h);
                h.Zombie.Target = p;
                h.Zombie.Slack = .55f;
                // Quem vem de longe apressa o passo quando ouve um barulho.
                float far = (p - h.Zombie.Position).magnitude;
                h.Zombie.Speed = target >= 1 ? 5.5f : far > .8f ? Mathf.Clamp(far * 1.8f, 1.5f, 3.4f) : .75f;
                h.Zombie.Reaching = now < pushUntil || (Alert == 2 && h.Phase % 1 > .5f);
                h.Zombie.RestYaw = Mathf.Atan2(-p.x * .6f, QueueZ - p.z - .5f) * Mathf.Rad2Deg;
            }
            if (game.Status == GameStatus.LostHorde && danger >= 1 && now >= busyUntil) StartAttack();
        }
    }
}
