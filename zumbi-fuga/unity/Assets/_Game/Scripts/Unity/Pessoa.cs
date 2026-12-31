using System.Collections.Generic;
using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>Um sobrevivente ou zumbi animado no cenário.</summary>
    sealed class Pessoa
    {
        static readonly Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();

        public readonly GameObject Go;
        public readonly bool Zombie;
        public readonly bool Female;
        public Vector3 Position;
        public Vector3 Target;
        public float Speed = 1.6f;
        public float Yaw = 180;
        /// <summary>Para onde olhar quando parado.</summary>
        public float RestYaw = 180;
        public bool Dead { get; private set; }

        readonly Transform body, hips, leftArm, rightArm, leftLeg, rightLeg, head;
        readonly Animation animation;
        readonly List<Material> clothes = new List<Material>();
        readonly GameObject disc, symbol;
        readonly Vector3 hipsRest;
        string playing;
        float diedAt, reach;

        // Atropelado: voa, cai, fica no chão e se levanta.
        enum Fall { None, Flying, Down, Rising }
        Fall fall;
        Vector3 flight;
        float fallAt, tumble, spin, lie, limp;
        const float Gravity = 22, RiseTime = .95f;
        public bool Fallen => fall != Fall.None;
        public bool Flying => fall == Fall.Flying;
        /// <summary>Acabou de bater no chão neste quadro.</summary>
        public bool Landed { get; private set; }
        /// <summary>Curvado para a frente, de 0 a 1, como quem trabalha na terra.</summary>
        public float Stoop;
        /// <summary>Altura do chão em cada ponto.</summary>
        public static System.Func<Vector3, float> Ground = _ => 0;
        public bool Reaching;
        /// <summary>A horda está perto: ninguém fica calmo na fila.</summary>
        public bool Worried;

        /// <summary>natural: com as roupas de sempre, sem a cor do grupo. child: criança.</summary>
        public Pessoa(string model, bool zombie, Transform parent, int seed, bool natural = false, bool child = false)
        {
            Zombie = zombie;
            Female = model.StartsWith("Female");
            Go = new GameObject(model);
            Go.transform.SetParent(parent, false);
            // Um pouco maiores que na vida real, para se ver bem na tela do celular.
            Go.transform.localScale = Vector3.one * (zombie ? 1.34f : child ? .74f : 1.25f);
            var instance = UnityEngine.Object.Instantiate(Resources.Load<GameObject>("M/Pessoas/" + model), Go.transform, false);
            body = instance.transform;
            hips = Find(body, "Bip01");
            leftArm = Find(body, "Bip01 L UpperArm");
            rightArm = Find(body, "Bip01 R UpperArm");
            leftLeg = Find(body, "Bip01 L Thigh");
            rightLeg = Find(body, "Bip01 R Thigh");
            head = Find(body, "Bip01 Head");
            big = child ? 1.28f : 1;
            hipsRest = hips.localPosition;

            foreach (var r in instance.GetComponentsInChildren<Renderer>())
            {
                var materials = r.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    string name = materials[i] == null ? "" : materials[i].name.Replace(" (Instance)", "");
                    var m = Modelos.Material("Pessoa", Modelos.Texture("M/Pessoas/" + name + "_color"), Color.white);
                    m.SetFloat("_Zumbi", zombie ? 1 : 0);
                    m.SetFloat("_Cutoff", name.EndsWith("opacity") ? .4f : 0);
                    if (!zombie && name.EndsWith("body")) { clothes.Add(m); if (!natural) m.SetFloat("_Roupa", .9f); }
                    materials[i] = m;
                }
                r.sharedMaterials = materials;
                if (r is SkinnedMeshRenderer skin) skin.updateWhenOffscreen = false;
            }

            animation = instance.GetComponent<Animation>();
            if (animation == null) animation = instance.AddComponent<Animation>();
            animation.playAutomatically = false;
            animation.cullingType = AnimationCullingType.AlwaysAnimate;
            string g = Female ? "f_" : "m_";
            foreach (var n in zombie
                ? new[] { g + "walk_drunk", g + "run_injured", "m_idle_angry_01" }
                : new[] { g + "idle_nervous_01", g + "idle_look_around_01", g + "idle_neutral_01", g + "run_fast_01", g + "walk_fast_01" })
                Add(n);

            if (!zombie && !natural)
            {
                disc = Modelos.Mark("anel", Color.white, Go.transform, 0, .04f, 0, .95f, .95f);
                symbol = Modelos.Mark("s0", Color.white, Go.transform, 0, .06f, .5f, .5f, .5f);
            }
            offset = seed * .37f;
        }

        readonly float offset, big;

        void Add(string name)
        {
            if (!clips.TryGetValue(name, out var clip)) clips[name] = clip = Resources.Load<AnimationClip>("M/Anim/" + name);
            if (clip == null) { Debug.LogWarning("Sem animação " + name); return; }
            clip.wrapMode = WrapMode.Loop;
            animation.AddClip(clip, name);
        }

        static Transform Find(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t)
            {
                var found = Find(c, name);
                if (found != null) return found;
            }
            return null;
        }

        public void Paint(Color color, string symbolName)
        {
            foreach (var m in clothes) m.color = color;
            disc.GetComponent<Renderer>().sharedMaterial.color = color;
            hasSymbol = symbolName != null;
            symbol.SetActive(hasSymbol);
            if (hasSymbol) symbol.GetComponent<Renderer>().sharedMaterial.mainTexture = Modelos.Ui(symbolName);
        }

        bool hasSymbol;

        /// <summary>Roupa própria de um morador especial.</summary>
        public void Wear(Color color, float tint)
        {
            foreach (var m in clothes) { m.color = color; m.SetFloat("_Roupa", tint); }
        }

        /// <summary>Alto da cabeça, para apoiar um chapéu.</summary>
        public Vector3 HeadTop => head.position + Vector3.up * .2f;

        public void Place(Vector3 p)
        {
            fall = Fall.None;
            limp = 0;
            body.localPosition = Vector3.zero;
            Position = Target = p;
            Dead = Reaching = false;
            reach = 0;
            Yaw = RestYaw;
            if (disc != null) { disc.SetActive(true); symbol.SetActive(hasSymbol); }
            Go.SetActive(true);
            playing = null;
        }

        public void Die()
        {
            if (Dead) return;
            Dead = true;
            diedAt = Time.unscaledTime;
            if (disc != null) { disc.SetActive(false); symbol.SetActive(false); }
        }

        /// <summary>Um carro bateu nele: sai voando na direção dada, gira no ar e cai de costas.</summary>
        public void Hit(Vector3 speed)
        {
            fall = Fall.Flying;
            flight = speed;
            fallAt = Time.unscaledTime;
            Yaw = Mathf.Atan2(-speed.x, -speed.z) * Mathf.Rad2Deg;
            tumble = 0;
            // Dá uma volta a mais quando a pancada é forte.
            lie = speed.y > 6 ? -450 : -90;
            spin = lie / Mathf.Max(.3f, 2 * speed.y / Gravity);
            limp = 1;
            Landed = false;
        }

        void UpdateFall(float dt)
        {
            Landed = false;
            float t = Time.unscaledTime - fallAt, floor = Ground(Position);
            if (fall == Fall.Flying)
            {
                flight.y -= Gravity * dt;
                Position += flight * dt;
                tumble = Mathf.Max(lie, tumble + spin * dt);
                Play("m_idle_angry_01", 2.4f);
                if (Position.y > floor || flight.y > 0) return;
                Position.y = floor;
                Landed = true;
                if (flight.y < -4) { flight = new Vector3(flight.x * .5f, -flight.y * .28f, flight.z * .5f); return; }
                fall = Fall.Down;
                fallAt = Time.unscaledTime;
            }
            else if (fall == Fall.Down)
            {
                // Escorrega um pouco e fica estendido.
                flight = Vector3.MoveTowards(new Vector3(flight.x, 0, flight.z), Vector3.zero, 14 * dt);
                Position += flight * dt;
                Position.y = Ground(Position);
                tumble = Mathf.MoveTowards(tumble, lie, 700 * dt);
                Play("m_idle_angry_01", .25f);
                if (t < 1.5f + offset % 1) return;
                fall = Fall.Rising;
                fallAt = Time.unscaledTime;
            }
            else
            {
                Play("m_idle_angry_01", 1);
                float e = Mathf.Clamp01(t / RiseTime);
                tumble = -90 * (1 - e * e * (3 - 2 * e));
                if (t >= RiseTime) { fall = Fall.None; tumble = 0; }
            }
        }

        void Play(string name, float speed)
        {
            var state = animation[name];
            if (state == null) return;
            state.speed = speed;
            if (playing == name) return;
            bool first = playing == null;
            playing = name;
            if (first) { animation.Play(name); state.normalizedTime = offset % 1; }
            else animation.CrossFade(name, Zombie && fall == Fall.None ? .35f : .15f);
        }

        /// <summary>Distância do alvo que faz alguém parado voltar a andar. Com folga, quem ronda dá uns passos e descansa; sem ela, treme no lugar.</summary>
        public float Slack = .05f;
        bool walking;
        public bool Moving => (Target - Position).sqrMagnitude > (walking ? .0025f : Slack * Slack);

        public void Update(float dt)
        {
            if (!Go.activeSelf) return;
            string g = Female ? "f_" : "m_";
            if (fall != Fall.None) UpdateFall(dt);
            else if (!Dead)
            {
                var d = Target - Position;
                walking = Moving;
                if (walking)
                {
                    Position = Vector3.MoveTowards(Position, Target, Speed * dt);
                    Yaw = Mathf.LerpAngle(Yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 1 - Mathf.Exp((Zombie ? -7 : -14) * dt));
                    if (Zombie) Play(Speed > 2.5f ? g + "run_injured" : g + "walk_drunk", Mathf.Clamp(Speed / 1.2f, .8f, 1.9f));
                    else Play(Speed > 2.5f ? g + "run_fast_01" : g + "walk_fast_01", Mathf.Clamp(Speed / 4f, .9f, 1.8f));
                }
                else
                {
                    Yaw = Mathf.LerpAngle(Yaw, RestYaw, 1 - Mathf.Exp((Zombie ? -3 : -8) * dt));
                    if (Zombie) Play("m_idle_angry_01", Reaching ? 1.1f : .6f);
                    else if (Worried) Play(g + "idle_nervous_01", 1.7f);
                    else Play(g + (offset % 1 < .4f ? "idle_nervous_01" : offset % 1 < .7f ? "idle_look_around_01" : "idle_neutral_01"), 1);
                }
            }
            Go.transform.localPosition = Position;
            Go.transform.localRotation = Quaternion.Euler(0, Yaw, 0);
        }

        /// <summary>Depois da animação: tira o deslocamento gravado nela, ergue os braços e derruba quem morreu.</summary>
        public void LateUpdate(float dt)
        {
            if (!Go.activeSelf) return;
            var p = hips.localPosition;
            hips.localPosition = new Vector3(hipsRest.x, p.y, hipsRest.z);

            if (big != 1) head.localScale = Vector3.one * big;
            float drop = Dead ? Mathf.Clamp01((Time.unscaledTime - diedAt) / .55f) : 0;
            drop *= drop;
            if (Dead && drop > .3f && animation.isPlaying) animation.Stop();
            body.localRotation = Quaternion.Euler(-20 * drop + Stoop * 34, 0, (offset * 5 % 2 < 1 ? 84 : -84) * drop);
            body.localPosition = new Vector3(0, .2f * drop, -.35f * Stoop);
            limp = Mathf.MoveTowards(limp, fall == Fall.Flying || fall == Fall.Down ? 1 : 0, dt * 2.5f);
            if (fall != Fall.None)
            {
                // Gira em volta do quadril, que baixa até o chão quando o corpo deita.
                body.localRotation = Quaternion.Euler(tumble, 0, 0);
                float flat = Mathf.Abs(Mathf.Sin(tumble * Mathf.Deg2Rad));
                body.localPosition = Vector3.up * Mathf.Lerp(.95f, .2f, flat) - body.localRotation * Vector3.up * .95f;
            }
            if (limp > 0) Flail();

            if (!Zombie || fall == Fall.Flying || fall == Fall.Down) return;
            reach = Mathf.MoveTowards(reach, Reaching ? 1 : Moving ? .75f : .45f, dt * 3);
            float swing = Mathf.Sin(Time.unscaledTime * (Reaching ? 4.5f : 2.2f) + offset * 9) * (Reaching ? 16 : 7);
            Raise(leftArm, swing);
            Raise(rightArm, -swing);
        }

        /// <summary>Pernas e braços soltos: agitam no ar e ficam largados no chão.</summary>
        void Flail()
        {
            float swing = fall == Fall.Flying ? Mathf.Sin(Time.unscaledTime * 19 + offset * 7) * 38 : 0, open = 24 + offset * 11 % 1 * 22;
            var side = Go.transform.rotation * body.localRotation;
            void Bend(Transform limb, float forward, float out_)
            {
                if (limb == null) return;
                limb.rotation = Quaternion.AngleAxis(forward * limp, side * Vector3.right) * Quaternion.AngleAxis(out_ * limp, side * Vector3.forward) * limb.rotation;
            }
            Bend(leftLeg, swing - 12, -open * .7f);
            Bend(rightLeg, -swing + 9, open * .55f);
            Bend(leftArm, -swing * 1.4f, -open * 1.6f);
            Bend(rightArm, swing * 1.4f, open * 1.9f);
        }

        void Raise(Transform arm, float swing)
        {
            if (arm == null || arm.childCount == 0) return;
            Transform elbow = null;
            foreach (Transform c in arm) if (c.name.Contains("Forearm")) elbow = c;
            if (elbow == null) return;
            var forward = Go.transform.forward;
            var want = (forward + Vector3.up * Mathf.Sin(swing * Mathf.Deg2Rad)).normalized;
            var turn = Quaternion.FromToRotation(elbow.position - arm.position, want);
            arm.rotation = Quaternion.Slerp(Quaternion.identity, turn, reach) * arm.rotation;
        }
    }
}
