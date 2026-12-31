using FugaLotada.Core;
using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>A decoração escolhida pelo jogador. Cada ponto de encaixe fica fora da avenida e das entradas, em todos os tamanhos da cidade.</summary>
    sealed partial class Refugio
    {
        /// <summary>No modo de decoração a câmera chega perto da entrada, onde ficam os pontos de encaixe.</summary>
        public bool Close;

        int DecorOf(Slot s) => city.Decor == null ? 0 : city.Decor[(int)s];

        Vector3 StatueAt => stage == 0 ? new Vector3(5.6f, 0, 1.2f) : new Vector3(7.4f, 0, -2.4f);
        static readonly Vector3 DogHouse = new Vector3(-5.7f, 0, -6.2f);

        static readonly Color Gold = Malha.Fixed(1.25f, .88f, .22f), Stone = Malha.Fixed(.62f, .60f, .56f), White = Malha.Fixed(1.05f, 1.05f, 1.05f), Blue = Malha.Fixed(.10f, .36f, .80f),
            Green = Malha.Fixed(.08f, .55f, .26f), Leaf1 = Malha.Fixed(.20f, .44f, .14f), Leaf2 = Malha.Fixed(.34f, .60f, .20f);

        void Decorate()
        {
            Flags(DecorOf(Slot.Flag));
            Pots(-1, DecorOf(Slot.TreeLeft));
            Pots(1, DecorOf(Slot.TreeRight));
            Lanterns(DecorOf(Slot.Light));
            Statue(DecorOf(Slot.Statue), StatueAt);
            int vehicle = DecorOf(Slot.Vehicle);
            if (vehicle > 0) Prop("Cenario/" + new[] { "viatura", "ambulancia", "helicoptero", "caminhao" }[vehicle - 1], -5.6f, -11.5f, 90, vehicle == 3 ? .7f : .85f);
            Den(DecorOf(Slot.Dog), DogHouse);
        }

        void Flags(int kind)
        {
            if (kind == 0) return;
            var m = new Malha();
            foreach (int side in new[] { -1, 1 })
            {
                var pole = new Vector3(side * 1.75f, 2.7f, South);
                m.Stake(pole, .06f, 2.5f, Iron);
                m.Round(pole + Vector3.up * 2.55f, Vector3.one * .22f, .1f, Gold);
                // O pano faz uma onda para não parecer uma tábua.
                for (int i = 0; i < 6; i++)
                {
                    var at = pole + new Vector3(side * (.19f + i * .27f), 1.85f, Mathf.Sin(i * 1.1f) * .09f);
                    var turn = Quaternion.Euler(0, Mathf.Cos(i * 1.1f) * -20 * side, 0);
                    for (int row = 0; row < 3; row++)
                    {
                        var c = kind == 1 ? (row == 1 ? White : Orange) : kind == 2 ? (row == 1 ? White : Blue) : kind == 3 ? Green : Malha.Fixed(.09f, .09f, .11f);
                        m.Box(at + Vector3.up * (.34f - row * .34f), new Vector3(.29f, .35f, .05f), c * (i % 2 == 0 ? 1 : .88f), turn);
                    }
                }
                var mark = pole + new Vector3(side * .87f, 1.85f, -.14f);
                if (kind == 3) // duas mãos dadas: o resgate em dupla
                {
                    m.Round(mark + Vector3.left * .17f, new Vector3(.5f, .5f, .06f), .24f, White);
                    m.Round(mark + new Vector3(.17f, 0, -.04f), new Vector3(.5f, .5f, .06f), .24f, Gold);
                }
                if (kind == 4) Star(m, mark, .42f, Gold);
            }
            Shape("bandeiras", m);
        }

        /// <summary>Estrela de cinco pontas em pé, de frente para a câmera.</summary>
        static void Star(Malha m, Vector3 at, float size, Color color)
        {
            for (int i = 0; i < 5; i++)
            {
                var turn = Quaternion.Euler(0, 0, i * 72);
                m.Box(at + turn * Vector3.up * size * .30f, new Vector3(size * .52f, size * .60f, size * .2f), color, turn);
                m.Box(at + turn * Vector3.up * size * .74f, new Vector3(size * .24f, size * .52f, size * .18f), color, turn);
            }
        }

        /// <summary>Dois vasos de cada lado da avenida.</summary>
        void Pots(int side, int kind)
        {
            if (kind == 0) return;
            foreach (float z in new[] { -1f, 2.8f })
            {
                var at = new Vector3(side * 2.4f, 0, z);
                var m = new Malha();
                m.Box(at + Vector3.up * .22f, new Vector3(.85f, .44f, .85f), Wood);
                m.Box(at + Vector3.up * .42f, new Vector3(.72f, .08f, .72f), Malha.Fixed(.20f, .13f, .08f));
                if (kind == 1 || kind == 4)
                {
                    m.Stake(at + Vector3.up * .4f, .07f, .9f, Wood);
                    var dark = kind == 1 ? Leaf1 : Malha.Fixed(1.0f, .42f, .62f);
                    var light = kind == 1 ? Leaf2 : Malha.Fixed(1.1f, .66f, .80f);
                    if (kind == 1) for (int i = 0; i < 4; i++) m.Round(at + Vector3.up * (.95f + i * .36f), new Vector3(1.15f - i * .27f, .42f, 1.15f - i * .27f), .2f, i % 2 == 0 ? dark : light);
                    else
                        for (int i = 0; i < 9; i++)
                        {
                            float a = i * 2.4f, r = .12f + i % 3 * .19f;
                            m.Round(at + new Vector3(Mathf.Cos(a) * r, 1.45f + i % 4 * .17f, Mathf.Sin(a) * r), Vector3.one * .52f, .26f, i % 2 == 0 ? dark : light);
                        }
                }
                else if (kind == 2)
                {
                    // Arbusto com laranjas.
                    m.Round(at + Vector3.up * .95f, new Vector3(1.1f, 1.05f, 1.1f), .5f, Leaf1);
                    for (int i = 0; i < 9; i++)
                    {
                        float a = i * 2.4f, h = -.25f + i % 4 * .2f;
                        m.Round(at + new Vector3(Mathf.Cos(a) * .5f, 1f + h, Mathf.Sin(a) * .5f), Vector3.one * .2f, .1f, Malha.Fixed(1.1f, .48f, .05f));
                    }
                }
                else
                {
                    // Girassóis trazidos da estrada.
                    for (int i = 0; i < 4; i++)
                    {
                        var foot = at + new Vector3((i % 2 - .5f) * .42f, .42f, (i / 2 - .5f) * .42f);
                        float h = .75f + i * .16f;
                        m.Stake(foot, .035f, h, Leaf2);
                        m.Round(foot + Vector3.up * h, new Vector3(.46f, .1f, .46f), .23f, Malha.Fixed(1.15f, .80f, .08f));
                        m.Round(foot + Vector3.up * (h + .04f), new Vector3(.2f, .1f, .2f), .1f, Malha.Fixed(.30f, .17f, .06f));
                    }
                }
                Shape("vaso", m);
            }
        }

        /// <summary>Entre os postes, sem encostar nas entradas das construções.</summary>
        void Lanterns(int kind)
        {
            if (kind == 0) return;
            var m = new Malha();
            int n = 0;
            foreach (float z in new[] { -6.4f, -2.7f, 1.9f, 6.2f })
                foreach (int side in new[] { -1, 1 })
                {
                    if (z > Stages[stage].far - 2) continue;
                    var at = new Vector3(side * 1.72f, 0, z);
                    var c = n++ % 2 == 0 ? new Color(1, .35f, .75f) : new Color(.3f, .7f, 1);
                    if (kind == 1)
                    {
                        // Tocha.
                        m.Stake(at, .08f, 1.25f, Wood);
                        m.Round(at + Vector3.up * 1.28f, new Vector3(.3f, .2f, .3f), .1f, Iron);
                        m.Round(at + Vector3.up * 1.48f, new Vector3(.24f, .42f, .24f), .12f, Malha.Fixed(2.6f, 1.1f, .2f));
                        m.Round(at + Vector3.up * 1.42f, new Vector3(.15f, .3f, .15f), .07f, Malha.Fixed(2.8f, 2.2f, .7f));
                        c = new Color(1, .55f, .18f);
                    }
                    else if (kind == 2)
                    {
                        // Refletor colorido no chão.
                        m.Round(at + Vector3.up * .1f, new Vector3(.42f, .2f, .42f), .1f, Iron);
                        m.Round(at + Vector3.up * .2f, new Vector3(.3f, .12f, .3f), .06f, Malha.Fixed(c.r * 2.2f, c.g * 2.2f, c.b * 2.2f));
                    }
                    else
                    {
                        // Lanterna dourada de festa.
                        m.Stake(at, .05f, 1.7f, Iron);
                        m.Round(at + Vector3.up * 1.75f, new Vector3(.46f, .56f, .46f), .22f, Malha.Fixed(2.2f, .5f, .22f));
                        foreach (float y in new[] { 1.48f, 2.02f }) m.Round(at + Vector3.up * y, new Vector3(.26f, .08f, .26f), .04f, Gold);
                        c = new Color(1, .5f, .25f);
                    }
                    c.a = night ? .5f : kind == 2 ? .3f : .16f;
                    Glow(at.x, at.z, night ? 4.6f : 2.6f, c);
                }
            Shape("luzes", m);
        }

        void Statue(int kind, Vector3 at)
        {
            if (kind == 0) return;
            var m = new Malha();
            m.Box(at + Vector3.up * .12f, new Vector3(1.5f, .24f, 1.5f), Stone);
            m.Box(at + Vector3.up * .6f, new Vector3(1.05f, .8f, 1.05f), Stone * .9f);
            m.Box(at + Vector3.up * 1.04f, new Vector3(1.25f, .12f, 1.25f), Stone);
            var top = at + Vector3.up * 1.1f;
            if (kind == 1) Star(m, top + Vector3.up * .85f, .85f, Gold);
            else if (kind == 2)
            {
                // Sino do socorro.
                foreach (int s in new[] { -1, 1 }) m.Box(top + new Vector3(s * .52f, .75f, 0), new Vector3(.12f, 1.5f, .16f), Wood);
                m.Box(top + Vector3.up * 1.5f, new Vector3(1.3f, .14f, .2f), Wood);
                for (int i = 0; i < 6; i++) { float r = .3f + i * i * .018f; m.Round(top + Vector3.up * (1.28f - i * .13f), new Vector3(r, .2f, r), .1f, Gold); }
                m.Round(top + Vector3.up * .52f, Vector3.one * .18f, .09f, Iron);
            }
            else
            {
                // Max sentado, em bronze.
                var bronze = Malha.Fixed(.78f, .46f, .18f);
                m.Round(top + new Vector3(0, .42f, .1f), new Vector3(.5f, .85f, .55f), .24f, bronze, Quaternion.Euler(-18, 0, 0));
                m.Round(top + new Vector3(0, 1.0f, -.12f), new Vector3(.46f, .44f, .46f), .2f, bronze);
                m.Round(top + new Vector3(0, .94f, -.42f), new Vector3(.24f, .2f, .3f), .09f, bronze);
                m.Round(top + new Vector3(0, .98f, -.58f), Vector3.one * .1f, .05f, Iron);
                foreach (int s in new[] { -1, 1 })
                {
                    m.Round(top + new Vector3(s * .25f, 1.05f, -.05f), new Vector3(.12f, .38f, .2f), .06f, bronze * .75f, Quaternion.Euler(0, 0, s * 14));
                    m.Box(top + new Vector3(s * .14f, .26f, -.24f), new Vector3(.14f, .52f, .14f), bronze);
                    m.Round(top + new Vector3(s * .26f, .14f, .14f), new Vector3(.2f, .28f, .5f), .09f, bronze);
                }
                m.Round(top + new Vector3(0, .77f, -.1f), new Vector3(.46f, .1f, .46f), .05f, Malha.Fixed(.8f, .1f, .08f));
            }
            Shape("estatua2", m);
        }

        /// <summary>O canto do Max: casinha; com pote e bola; e a casinha dourada da família.</summary>
        void Den(int kind, Vector3 at)
        {
            if (kind == 0) return;
            var m = new Malha();
            var wall = kind == 3 ? Malha.Fixed(1.1f, .82f, .35f) : Malha.Fixed(.72f, .50f, .28f);
            var roof = kind == 1 ? Malha.Fixed(.75f, .14f, .10f) : kind == 2 ? Blue : Malha.Fixed(.55f, .12f, .45f);
            m.Box(at + new Vector3(0, .45f, .1f), new Vector3(1.05f, .9f, 1), wall);
            m.Round(at + new Vector3(0, .36f, -.42f), new Vector3(.52f, .7f, .1f), .24f, Malha.Fixed(.05f, .04f, .04f));
            foreach (int s in new[] { -1, 1 }) m.Box(at + new Vector3(s * .33f, 1.1f, .05f), new Vector3(.86f, .1f, 1.3f), roof, Quaternion.Euler(0, 0, s * -38));
            m.Round(at + new Vector3(0, 1.0f, -.6f), new Vector3(.34f, .13f, .05f), .06f, White);
            foreach (int s in new[] { -1, 1 }) m.Round(at + new Vector3(s * .17f, 1.0f, -.6f), new Vector3(.13f, .22f, .05f), .06f, White);
            if (kind > 1)
            {
                m.Round(at + new Vector3(.95f, .1f, -.35f), new Vector3(.42f, .2f, .42f), .1f, Malha.Fixed(.8f, .12f, .1f));
                m.Round(at + new Vector3(.95f, .18f, -.35f), new Vector3(.3f, .1f, .3f), .05f, Malha.Fixed(.35f, .2f, .1f));
                m.Round(at + new Vector3(-.95f, .16f, -.3f), Vector3.one * .32f, .16f, Malha.Fixed(.6f, 1.1f, .15f));
            }
            if (kind > 2) Star(m, at + new Vector3(0, 1.75f, 0), .32f, Gold);
            Shape("casinha", m);
        }

        /// <summary>O piso da avenida: null usa o que a cidade já tem.</summary>
        (string texture, Color tone)? Pavement()
        {
            switch (DecorOf(Slot.Floor))
            {
                case 1: return ("cobblestone_floor_04", new Color(1.25f, 1.2f, 1.1f));
                case 2: return ("concrete_pavers", new Color(1.55f, .82f, .58f));
                case 3: return ("concrete_pavers", new Color(1.75f, 1.45f, .80f));
                default: return null;
            }
        }
    }
}
