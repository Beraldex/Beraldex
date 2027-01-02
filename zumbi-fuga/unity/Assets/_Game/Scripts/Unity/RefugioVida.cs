using FugaLotada.Core;
using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>O que o jogador conquistou no refúgio e aparece no cenário. Uma fotografia do progresso, sem regras.</summary>
    struct Cidade
    {
        public int Story, Lights, Clock, Crop, Gear, Gate;
        public bool[] Met;
        public int[] Spot;
        public bool Party, Family, Trained, Escorted, Post, Camp, Found, Signal;
        public int Garden, Tower, Workshop, Copter;   // níveis e partes do helicóptero
        public bool[] Away;
        public int[] Decor;

        /// <summary>A cidade de um amigo, só com o que ele deixa ver.</summary>
        public static Cidade Of(CityLook l)
        {
            var c = new Cidade
            {
                Story = l.Story, Lights = l.Lights, Party = l.Has(CityLook.Party), Family = l.Has(CityLook.Family), Trained = l.Has(CityLook.Trained), Escorted = l.Has(CityLook.Escorted),
                Post = l.Has(CityLook.Post), Camp = l.Has(CityLook.Camp), Found = l.Has(CityLook.Found), Signal = l.Has(CityLook.Signal),
                Garden = l.Garden, Tower = l.Tower, Workshop = l.Workshop, Copter = l.Copter, Met = new bool[6], Spot = l.Spot, Away = new bool[6], Decor = l.Decor
            };
            for (int i = 0; i < 6; i++) c.Met[i] = (l.Met >> i & 1) == 1;
            return c;
        }

        static int Of(Progress p, Pick what) => p.PickOpen(what) ? p.Style(what) : 1;

        public static Cidade Of(Progress p)
        {
            var c = new Cidade
            {
                Story = p.StoryReady ? p.Story : -1, Lights = p.Lights, Clock = Of(p, Pick.Clock), Crop = Of(p, Pick.Greenhouse), Gear = Of(p, Pick.Gear), Gate = Of(p, Pick.Gate), Party = p.Celebrated, Met = new bool[6], Spot = new int[6], Away = new bool[6],
                Family = p.MissionWon(Special.Radio) && !p.SceneReady(Scene.Radio), Trained = p.MissionWon(Special.Training), Escorted = p.Met(Resident.Marcos),
                Garden = p.UpgradeLevel(Upgrade.Garden), Tower = p.UpgradeLevel(Upgrade.Tower), Workshop = p.UpgradeLevel(Upgrade.Workshop),
                Post = p.GuardPost, Copter = p.CopterParts,
                Camp = p.SceneSeen(Scene.HelenaCamp), Found = p.SceneSeen(Scene.MaxFamily), Signal = p.SceneSeen(Scene.SofiaRadio), Decor = p.DecorNow()
            };
            for (int i = 0; i < 6; i++) { c.Met[i] = p.Met((Resident)i); c.Spot[i] = p.SpotOf((Resident)i); c.Away[i] = p.Away((Resident)i); }
            return c;
        }
    }

    sealed partial class Refugio
    {
        Cidade city;
        Cachorro max;
        float gatherUntil, partyUntil, nextRocket, maxNext;

        /// <summary>Modelo, cor da roupa e quanto ela tinge, na ordem de Resident.</summary>
        static readonly (string model, Color cloth, float tint)[] Looks =
        {
            ("Male_Adult_08", new Color(.16f, .30f, .55f), .85f), ("Female_Adult_02", new Color(.95f, .97f, 1f), .95f),
            ("Male_Adult_06", new Color(.30f, .48f, .20f), .8f), ("Police_Male_01", Color.white, 0),
            ("Female_Adult_05", new Color(.55f, .85f, .92f), .9f), (null, Color.white, 0)
        };

        static readonly Mesh[] hats = new Mesh[6];

        /// <summary>O chapéu diz quem é quem de longe.</summary>
        internal static (string model, Color cloth, float tint) LookOf(int resident) => Looks[resident];
        internal static Mesh Hat(int resident)
        {
            if (hats[resident] != null) return hats[resident];
            var m = new Malha();
            switch ((Resident)resident)
            {
                case Resident.Nando: // boné laranja
                    m.Round(new Vector3(0, .06f, 0), new Vector3(.27f, .20f, .29f), .13f, Malha.Fixed(.95f, .42f, .06f));
                    m.Round(new Vector3(0, .02f, .19f), new Vector3(.22f, .03f, .22f), .015f, Malha.Fixed(.75f, .30f, .04f));
                    break;
                case Resident.Helena: // touca branca com a cruz
                    m.Round(new Vector3(0, .08f, 0), new Vector3(.27f, .19f, .28f), .09f, Malha.Fixed(1.1f, 1.1f, 1.12f));
                    foreach (var at in new[] { new Vector3(0, .09f, .145f), new Vector3(0, .18f, 0) })
                    {
                        bool top = at.z == 0;
                        m.Box(at, top ? new Vector3(.17f, .02f, .05f) : new Vector3(.13f, .04f, .02f), Malha.Fixed(.05f, .60f, .28f));
                        m.Box(at, top ? new Vector3(.05f, .02f, .17f) : new Vector3(.04f, .13f, .02f), Malha.Fixed(.05f, .60f, .28f));
                    }
                    break;
                case Resident.Joao: // chapéu de palha
                    m.Round(new Vector3(0, .02f, 0), new Vector3(.66f, .04f, .66f), .02f + .31f, Malha.Fixed(.93f, .76f, .40f));
                    m.Round(new Vector3(0, .10f, 0), new Vector3(.29f, .22f, .30f), .11f, Malha.Fixed(.96f, .80f, .45f));
                    m.Round(new Vector3(0, .055f, 0), new Vector3(.31f, .05f, .32f), .025f, Malha.Fixed(.62f, .16f, .10f));
                    break;
                case Resident.Marcos: // quepe
                    m.Round(new Vector3(0, .11f, 0), new Vector3(.38f, .09f, .38f), .045f + .14f, Malha.Fixed(.09f, .13f, .26f));
                    m.Round(new Vector3(0, .05f, 0), new Vector3(.28f, .10f, .29f), .05f, Malha.Fixed(.05f, .07f, .14f));
                    m.Round(new Vector3(0, .01f, .17f), new Vector3(.22f, .03f, .14f), .015f, Malha.Fixed(.02f, .02f, .03f));
                    m.Round(new Vector3(0, .09f, .17f), new Vector3(.08f, .08f, .03f), .03f, Malha.Fixed(1.3f, 1f, .3f));
                    break;
                default: // capacete amarelo e óculos
                    m.Round(new Vector3(0, .07f, 0), new Vector3(.31f, .24f, .34f), .15f, Malha.Fixed(1f, .78f, .08f));
                    m.Round(new Vector3(0, .01f, .04f), new Vector3(.35f, .03f, .42f), .015f, Malha.Fixed(.9f, .68f, .05f));
                    break;
            }
            return hats[resident] = m.Build();
        }

        static Vector3 WorkSpot(int resident, float w)
        {
            switch ((Resident)resident)
            {
                case Resident.Nando: return new Vector3(-w + 3.3f, 0, 4.5f);
                case Resident.Helena: return Plan[8].Front + new Vector3(1.5f, 0, .1f);
                case Resident.Joao: return new Vector3(5.6f, 0, -1.2f);
                case Resident.Marcos: return Plan[5].Front + new Vector3(-.6f, 0, .4f);
                case Resident.Sofia: return Plan[7].Front + new Vector3(-.2f, 0, .1f);
                default: return Plan[1].Front;
            }
        }

        Vector3 SpotFor(int resident, float w)
        {
            switch (city.Spot[resident])
            {
                case 1: return Plan[2].At + Quaternion.Euler(0, new[] { 160, 128, 240, 310, 96, 178 }[resident], 0) * Vector3.forward * (resident == 5 ? 1.7f : 2.1f);
                case 2: return Plan[6].Front + new Vector3((resident % 3 - 1) * .95f, 0, resident / 3 * -.9f);
                default: return WorkSpot(resident, w);
            }
        }

        void AddResidents(float w)
        {
            max = null;
            if (city.Met == null) return; // quem está em expedição não aparece na cidade
            for (int i = 0; i < 5; i++)
            {
                if (!city.Met[i] || city.Away[i]) continue;
                var (model, cloth, tint) = Looks[i];
                var m = Add(model, city.Spot[i] == 3 ? 0 : 6, SpotFor(i, w));
                m.Resident = i;
                m.Who.Wear(cloth, tint);
                m.Who.RestYaw = city.Spot[i] == 1 ? Quaternion.LookRotation(Plan[2].At - m.Home).eulerAngles.y : 180;
                m.Hat = Modelos.Object("chapeu", Hat(i), Malha.Tint(Color.white), scene, false).transform;
            }
            if (!city.Met[5] || city.Away[5]) return;
            max = new Cachorro(scene);
            max.Place(city.Spot[5] == 0 || city.Spot[5] == 3 ? Plan[1].Front : SpotFor(5, w));
        }

        /// <summary>O que as missões e as obras deixaram na cidade.</summary>
        void Souvenirs(float z1)
        {
            if (city.Lights > 0) StringLights(z1);
            if (city.Family) Prop("Cenario/tenda", -8.6f, 22.4f, 150, .8f);
            if (city.Trained)
            {
                for (int i = 0; i < 4; i++) Prop("Cenario/cone", 3.2f + i * 1.25f, 14.4f + i % 2 * .5f, i * 40);
                var m = new Malha();
                m.Stake(new Vector3(2.7f, 0, 15.4f), .06f, 2.6f, Malha.Fixed(.35f, .37f, .40f));
                for (int x = 0; x < 4; x++)
                    for (int y = 0; y < 3; y++)
                        m.Box(new Vector3(2.9f + x * .26f, 2.45f - y * .24f, 15.4f), new Vector3(.26f, .24f, .03f), (x + y) % 2 == 0 ? Malha.Fixed(1.05f, 1.05f, 1.05f) : Malha.Fixed(.05f, .05f, .06f));
                Shape("bandeira", m);
            }
            if (city.Escorted) foreach (int s in new[] { -1, 1 }) Prop("Cenario/barreira", s * 3.1f, South - 1.5f, s * 14, .8f);
            Growth();
            if (city.Party) Horn(new Vector3(3.7f, 0, 26.6f));
        }

        /// <summary>Estátua da buzina dourada: pedestal de pedra, corneta e pera.</summary>
        void Horn(Vector3 at)
        {
            var m = new Malha();
            Color stone = Malha.Fixed(.62f, .60f, .56f), gold = Malha.Fixed(1.25f, .88f, .22f), deep = Malha.Fixed(.55f, .34f, .06f), black = Malha.Fixed(.07f, .07f, .08f);
            m.Box(at + Vector3.up * .15f, new Vector3(1.7f, .3f, 1.7f), stone);
            m.Box(at + Vector3.up * .8f, new Vector3(1.15f, 1.1f, 1.15f), stone * .92f);
            m.Box(at + Vector3.up * 1.4f, new Vector3(1.4f, .16f, 1.4f), stone);
            var turn = Quaternion.Euler(-24, 205, 0);
            var c = at + Vector3.up * 2.15f;
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f, r = .14f + t * t * .62f;
                m.Round(c + turn * new Vector3(0, 0, -.55f + t * 1.35f), new Vector3(r, r, .26f), .13f + r * .35f, gold, turn);
            }
            m.Round(c + turn * new Vector3(0, 0, .86f), new Vector3(.56f, .56f, .1f), .28f, deep, turn);
            m.Round(c + turn * new Vector3(0, 0, -.86f), new Vector3(.5f, .5f, .6f), .25f, black, turn);
            m.Box(at + new Vector3(0, .85f, -.6f), new Vector3(.75f, .36f, .05f), gold);
            Shape("estatua", m);
            Glow(at.x, at.z, 4.4f, new Color(1, .8f, .3f, night ? .4f : .14f));
        }

        /// <summary>Fios com lâmpadas em ziguezague sobre a avenida, presos nos postes.</summary>
        void StringLights(float z1)
        {
            var m = new Malha();
            Color wire = Malha.Fixed(.08f, .08f, .09f);
            Color[] colors = { Malha.Fixed(2.2f, .35f, .25f), Malha.Fixed(2.1f, 1.6f, .3f), Malha.Fixed(.3f, 1.9f, .5f), Malha.Fixed(.35f, .8f, 2.3f), Malha.Fixed(1.9f, .5f, 1.8f) };
            int n = 0;
            for (float z = -5; z + 6.2f < z1 - 2; z += 6.2f)
                foreach (int s in new[] { -1, 1 })
                {
                    Vector3 a = new Vector3(s * 1.75f, 2.8f, z), b = new Vector3(-s * 1.75f, 2.8f, z + 6.2f), last = a;
                    for (int i = 1; i <= 9; i++, n++)
                    {
                        float t = i / 9f;
                        var p = Vector3.Lerp(a, b, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * .55f;
                        m.Box((last + p) / 2, new Vector3(.03f, .03f, (p - last).magnitude), wire, Quaternion.LookRotation(p - last));
                        last = p;
                        if (i == 9) break;
                        var c = city.Lights == 1 ? Malha.Fixed(2.3f, 2f, 1.3f) : city.Lights == 2 ? colors[n % colors.Length] : Malha.Fixed(.32f, .31f, .28f);
                        m.Round(p + Vector3.down * .1f, Vector3.one * .21f, .105f, c);
                    }
                    if (city.Lights == 3) continue;
                    Glow(0, z + 3.1f + s * .2f, night ? 5 : 2.4f, city.Lights == 1 ? new Color(1, .86f, .55f, night ? .30f : .10f)
                        : new Color(s > 0 ? 1 : .4f, .5f, s > 0 ? .5f : 1, night ? .30f : .10f));
                }
            Shape("varal", m);
        }

        /// <summary>Todos largam o que fazem e vão para a fogueira.</summary>
        public void Gather()
        {
            gatherUntil = Now + 11;
            int n = 0;
            foreach (var m in people)
            {
                if (m.Role != 0 && m.Role != 6) continue;
                var seat = Plan[2].At + Quaternion.Euler(0, 95 + n++ * 27 % 230, 0) * Vector3.forward * (2.1f + n % 2 * .7f);
                m.Way.Clear();
                m.Way.Enqueue(new Vector3(m.Phase > 3.1f ? .75f : -.75f, 0, m.Who.Position.z));
                m.Way.Enqueue(new Vector3(.75f, 0, seat.z));
                m.Way.Enqueue(seat);
                m.Until = gatherUntil;
                m.Who.RestYaw = Quaternion.LookRotation(Plan[2].At - seat).eulerAngles.y;
            }
            effects.Burst(Plan[2].At + Vector3.up * 1.4f, 26, new Color(1, .7f, .25f), 5);
        }

        /// <summary>Fogos sobre a praça.</summary>
        public void Fireworks() => partyUntil = Now + 9;

        public void CheerMax() { max?.Cheer(); }
        public bool HasMax => max != null;
        public Vector3 MaxTop => max.Position + Vector3.up * 1.7f;
        /// <summary>Qual morador especial é esta pessoa, ou -1.</summary>
        public int ResidentOf(int person) => people[person].Resident;
        public bool IsFemale(int person) => people[person].Who.Female;
        public bool Night => night;

        void UpdateLife(float now, float dt)
        {
            if (max != null)
            {
                int spot = city.Spot[5];
                max.Lying = spot == 1 || spot == 2;
                if (!max.Moving && now > maxNext && !max.Lying)
                {
                    maxNext = now + UnityEngine.Random.Range(1.5f, 5);
                    // Corre pela avenida e entre as pessoas, sem entrar nas construções.
                    var goal = spot == 3 ? new Vector3(UnityEngine.Random.Range(-1, 1f), 0, UnityEngine.Random.Range(-5f, Stages[stage].far - 2))
                        : Plan[1].Front + new Vector3(UnityEngine.Random.Range(-.5f, 2.6f), 0, UnityEngine.Random.Range(-.8f, 1.6f));
                    max.Target = goal;
                    max.RestYaw = UnityEngine.Random.Range(130, 230);
                }
                max.Update(dt);
            }
            LiveGrowth(now);
            if (now < partyUntil && now > nextRocket)
            {
                nextRocket = now + .3f;
                var at = new Vector3(UnityEngine.Random.Range(-6f, 6), UnityEngine.Random.Range(5f, 8), UnityEngine.Random.Range(-4f, Mathf.Min(14, Stages[stage].far - 4)));
                effects.Burst(at, 70, Color.HSVToRGB(UnityEngine.Random.value, .7f, 1), 8);
                Sound(UnityEngine.Random.value < .5f ? "moeda" : "combo");
            }
        }

        void LateLife()
        {
            foreach (var m in people)
            {
                if (m.Hat == null) continue;
                m.Hat.position = m.Who.HeadTop;
                m.Hat.rotation = Quaternion.Euler(0, m.Who.Yaw, 0);
                m.Hat.localScale = Vector3.one * 1.14f;
            }
        }
    }
}
