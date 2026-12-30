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

        readonly Transform body, hips, leftArm, rightArm;
        readonly Animation animation;
        readonly List<Material> clothes = new List<Material>();
        readonly GameObject disc, symbol;
        readonly Vector3 hipsRest;
        string playing;
        float diedAt, reach;
        public bool Reaching;

        public Pessoa(string model, bool zombie, Transform parent, int seed)
        {
            Zombie = zombie;
            Female = model.StartsWith("Female");
            Go = new GameObject(model);
            Go.transform.SetParent(parent, false);
            // Um pouco maiores que na vida real, para se ver bem na tela do celular.
            Go.transform.localScale = Vector3.one * (zombie ? 1.34f : 1.25f);
            var instance = UnityEngine.Object.Instantiate(Resources.Load<GameObject>("M/Pessoas/" + model), Go.transform, false);
            body = instance.transform;
            hips = Find(body, "Bip01");
            leftArm = Find(body, "Bip01 L UpperArm");
            rightArm = Find(body, "Bip01 R UpperArm");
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
                    if (!zombie && name.EndsWith("body")) { clothes.Add(m); m.SetFloat("_Roupa", .9f); }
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

            if (!zombie)
            {
                disc = Modelos.Mark("anel", Color.white, Go.transform, 0, .04f, 0, .95f, .95f);
                symbol = Modelos.Mark("s0", Color.white, Go.transform, 0, .06f, .5f, .5f, .5f);
            }
            offset = seed * .37f;
        }

        readonly float offset;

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
            symbol.GetComponent<Renderer>().sharedMaterial.mainTexture = Modelos.Ui(symbolName);
        }

        public void Place(Vector3 p)
        {
            Position = Target = p;
            Dead = Reaching = false;
            reach = 0;
            Yaw = RestYaw;
            if (disc != null) { disc.SetActive(true); symbol.SetActive(true); }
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

        void Play(string name, float speed)
        {
            var state = animation[name];
            if (state == null) return;
            state.speed = speed;
            if (playing == name) return;
            bool first = playing == null;
            playing = name;
            if (first) { animation.Play(name); state.normalizedTime = offset % 1; }
            else animation.CrossFade(name, .15f);
        }

        public bool Moving => (Target - Position).sqrMagnitude > .0025f;

        public void Update(float dt)
        {
            if (!Go.activeSelf) return;
            string g = Female ? "f_" : "m_";
            if (!Dead)
            {
                var d = Target - Position;
                if (Moving)
                {
                    Position = Vector3.MoveTowards(Position, Target, Speed * dt);
                    Yaw = Mathf.LerpAngle(Yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 1 - Mathf.Exp(-14 * dt));
                    if (Zombie) Play(Speed > 2.5f ? g + "run_injured" : g + "walk_drunk", Mathf.Clamp(Speed / 1.2f, .8f, 1.9f));
                    else Play(Speed > 2.5f ? g + "run_fast_01" : g + "walk_fast_01", Mathf.Clamp(Speed / 4f, .9f, 1.8f));
                }
                else
                {
                    Yaw = Mathf.LerpAngle(Yaw, RestYaw, 1 - Mathf.Exp(-8 * dt));
                    if (Zombie) Play("m_idle_angry_01", Reaching ? 1.7f : .6f);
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

            float fall = Dead ? Mathf.Clamp01((Time.unscaledTime - diedAt) / .55f) : 0;
            fall *= fall;
            if (Dead && fall > .3f && animation.isPlaying) animation.Stop();
            body.localRotation = Quaternion.Euler(-20 * fall, 0, (offset * 5 % 2 < 1 ? 84 : -84) * fall);
            body.localPosition = new Vector3(0, .2f * fall, 0);

            if (!Zombie) return;
            reach = Mathf.MoveTowards(reach, Reaching ? 1 : Moving ? .75f : .45f, dt * 3);
            float swing = Mathf.Sin(Time.unscaledTime * (Reaching ? 11 : 2.2f) + offset * 9) * (Reaching ? 22 : 7);
            Raise(leftArm, swing);
            Raise(rightArm, -swing);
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
