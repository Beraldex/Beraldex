using System;
using System.Collections.Generic;
using FugaLotada.Core;
using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>As obras das regiões: terreno, materiais, estrutura e a construção pronta, montadas com malhas simples e os modelos que o jogo já tem.</summary>
    sealed partial class Distrito
    {
        static readonly Color Wood = Malha.Fixed(.50f, .34f, .21f), Plank = Malha.Fixed(.66f, .48f, .30f), Iron = Malha.Fixed(.22f, .24f, .27f), Steel = Malha.Fixed(.58f, .62f, .66f),
            Stone = Malha.Fixed(.66f, .64f, .60f), White = Malha.Fixed(.98f, .97f, .93f), Glass = Malha.Fixed(.20f, .28f, .36f), Water = Malha.Fixed(.22f, .52f, .68f), Leaf = Malha.Fixed(.30f, .52f, .20f),
            Red = Malha.Fixed(.82f, .20f, .14f), Blue = Malha.Fixed(.18f, .42f, .72f), Yellow = Malha.Fixed(.98f, .74f, .16f), Orange = Malha.Fixed(.95f, .46f, .10f), Gold = Malha.Fixed(1.25f, .88f, .24f), Dirt = Malha.Fixed(.30f, .21f, .13f);

        /// <summary>Peças de uma construção em volta de um ponto. A frente olha para a câmera (-z).</summary>
        sealed class Peca
        {
            public readonly Malha M = new Malha();
            public bool Lit;
            public Color Lamp;
            public Vector3 O;
            public Peca At(float x, float z) { O = new Vector3(x, 0, z); return this; }
            /// <summary>y é a base da caixa.</summary>
            public Peca Box(float x, float y, float z, float w, float h, float d, Color c, float yaw = 0) { M.Box(O + new Vector3(x, y + h / 2, z), new Vector3(w, h, d), c, yaw == 0 ? (Quaternion?)null : Quaternion.Euler(0, yaw, 0)); return this; }
            public Peca Ball(float x, float y, float z, float w, float h, float d, Color c, float radius = -1) { M.Round(O + new Vector3(x, y, z), new Vector3(w, h, d), radius < 0 ? Mathf.Min(w, h, d) / 2 : radius, c); return this; }
            public Peca Pole(float x, float z, float r, float h, Color c) { M.Stake(O + new Vector3(x, 0, z), r, h, c); return this; }
            /// <summary>Telhado de duas águas com a cumeeira na largura.</summary>
            public Peca Gable(float y, float w, float d, float rise, Color c)
            {
                float slope = Mathf.Sqrt(d * d / 4 + rise * rise), angle = Mathf.Atan2(rise, d / 2) * Mathf.Rad2Deg;
                foreach (int s in new[] { -1, 1 })
                    M.Box(O + new Vector3(0, y + rise / 2, s * d / 4), new Vector3(w, .16f, slope + .25f), s < 0 ? c : c * .8f, Quaternion.Euler(s * angle, 0, 0));
                for (int i = 1; i < 5; i++) M.Box(O + new Vector3(0, y + rise * i / 5 + .02f, -d / 2 * (1 - i / 5f)), new Vector3(w, .1f, .1f), c * .78f, Quaternion.Euler(-angle, 0, 0));
                return this;
            }
            /// <summary>As paredes triangulares embaixo do telhado.</summary>
            public Peca Ends(float y, float w, float d, float rise, Color c)
            {
                for (int i = 0; i < 4; i++) Box(0, y + rise * i / 4, 0, w, rise / 4, d * (1 - (i + .6f) / 4), c);
                return this;
            }
            public Peca Window(float x, float y, float z, float w = .7f, float h = .8f)
            {
                Box(x, y - .07f, z, w + .16f, h + .14f, .08f, White);
                Box(x, y, z - .04f, w, h, .08f, Lit ? Lamp * .85f : Glass);
                return this;
            }
            public Peca Windows(int n, float y, float z, float wide, float w = .7f, float h = .8f) { for (int i = 0; i < n; i++) Window((i - (n - 1) / 2f) * wide, y, z, w, h); return this; }
            public Peca Door(float x, float z, Color c, float w = .9f, float h = 1.6f) { Box(x, 0, z, w + .2f, h + .1f, .08f, White); Box(x, 0, z - .05f, w, h, .08f, c); Ball(x + w * .3f, h * .5f, z - .12f, .1f, .1f, .1f, Gold); return this; }
            public Peca Sign(float x, float y, float z, float w, float h, Color c, Color mark) { Box(x, y, z, w, h, .1f, c); Box(x, y + h * .3f, z - .06f, w * .7f, h * .14f, .05f, mark); Box(x, y + h * .58f, z - .06f, w * .5f, h * .14f, .05f, mark); return this; }
            public Peca Flag(float x, float z, float h, Color c, Color stripe) { Pole(x, z, .06f, h, Iron); Box(x + .62f, h - .85f, z, 1.2f, .75f, .05f, c); Box(x + .62f, h - .58f, z, 1.2f, .22f, .07f, stripe); return this; }
            public Peca Flowers(float x, float z, float w, int n, params Color[] colors)
            {
                Box(x, 0, z, w, .26f, .6f, Wood); Box(x, .05f, z, w - .12f, .26f, .48f, Dirt);
                for (int i = 0; i < n; i++) { float a = x - w / 2 + .25f + i * (w - .5f) / Mathf.Max(1, n - 1); Ball(a, .42f, z, .26f, .3f, .26f, Leaf); Ball(a, .62f, z, .2f, .2f, .2f, colors[i % colors.Length]); }
                return this;
            }
            public Peca Bulbs(float x0, float z0, float x1, float z1, float y, int n, Func<int, Color> color)
            {
                for (int i = 0; i <= n; i++)
                {
                    float t = i / (float)n, sag = 4 * t * (1 - t) * .5f;
                    Ball(Mathf.Lerp(x0, x1, t), y - sag, Mathf.Lerp(z0, z1, t), .2f, .2f, .2f, Lit ? color(i) : Steel);
                }
                return this;
            }
        }

        int Style(Pick p) => progress.PickOpen(p) ? progress.Style(p) : 1;

        /// <summary>Uma obra na etapa em que está, num objeto só que pode crescer do chão.</summary>
        GameObject Raise(Mark mark, int stage)
        {
            var spot = Places[mark.No];
            var go = new GameObject("obra" + mark.No);
            go.transform.SetParent(scene, false);
            go.transform.localPosition = new Vector3(spot.x, 0, spot.z);
            if (mark.Shape == Shape.Countdown && Won >= 980) { Countdown(go.transform); return go; }
            bool inside = mark.Shape == Shape.Monument; // divide o lugar com a grande praça
            if (stage < Progress.Ready && !inside) Works(mark, stage, spot, go.transform);
            if (stage < 4) return go;
            var b = new Peca { Lit = stage >= 5, Lamp = LampColor(mark.No) };
            Finish(mark, b, go.transform, stage == Progress.Ready);
            Solid("casa", b.M, go.transform);
            if (stage >= 5 && night) Glow(0, -spot.d / 2, 6, new Color(1, .8f, .46f, .3f), go.transform);
            return go;
        }

        /// <summary>O canteiro de obras: mato, terreno limpo, materiais e estrutura. Cada etapa deixa a sua marca até a abertura.</summary>
        void Works(Mark mark, int stage, (float x, float z, float w, float d, float top) s, Transform at)
        {
            var b = new Peca();
            float w = s.w * .86f, d = s.d * .8f;
            if (stage == 0)
            {
                for (int i = 0; i < 9; i++) b.Box(Roll(-w / 2, w / 2), 0, Roll(-d / 2, d / 2), Roll(.4f, 1.1f), Roll(.15f, .45f), Roll(.3f, .8f), Stone * Roll(.55f, .85f), Roll(0, 90));
                for (int i = 0; i < 7; i++) b.Ball(Roll(-w / 2, w / 2), .2f, Roll(-d / 2, d / 2), .7f, .5f, .7f, Leaf * Roll(.7f, 1));
                Solid("mato", b.M, at);
                return;
            }
            Floor("brown_mud_dry", new Color(1.1f, 1, .9f), .2f, 0, 0, w, d, .04f, at);
            foreach (int x in new[] { -1, 1 })
            {
                b.Pole(x * w / 2, -d / 2, .07f, .8f, Plank).Pole(x * w / 2, d / 2, .07f, .8f, Plank);
                b.Box(x * w / 2, .6f, 0, .04f, .12f, d, Yellow);
            }
            b.Box(0, .6f, -d / 2, w, .12f, .04f, Yellow).Box(0, .6f, d / 2, w, .12f, .04f, Yellow);
            if (stage >= 2)
            {
                for (int i = 0; i < 4; i++) b.Box(-w * .28f, i * .14f, -d * .3f, 1.7f, .12f, .6f, Plank * (1 - i % 2 * .12f), i * 4);
                for (int i = 0; i < 6; i++) b.Box(w * .28f + i % 3 * .36f - .36f, i / 3 * .24f, -d * .32f, .32f, .22f, .5f, Malha.Fixed(.70f, .34f, .22f));
                Prop("Cenario/cone", 0, -d * .36f, 0, .9f, at);
            }
            if (stage == 3)
            {
                float h = Mathf.Min(3, s.top * .55f);
                foreach (float x in new[] { -w * .38f, 0, w * .38f })
                    foreach (int z in new[] { -1, 1 }) b.Box(x, 0, z * d * .3f, .2f, h, .2f, Wood);
                foreach (int z in new[] { -1, 1 }) b.Box(0, h, z * d * .3f, w * .86f, .18f, .2f, Plank);
                foreach (float x in new[] { -w * .38f, 0, w * .38f }) b.Box(x, h, 0, .18f, .18f, d * .7f, Plank);
                b.Box(0, 0, d * .3f, w * .78f, h * .45f, .18f, Stone);
            }
            if (stage >= 4)
            {
                // Andaime ao lado da construção quase pronta.
                float x = w * .46f, h = Mathf.Min(3.4f, s.top * .7f);
                foreach (float z in new[] { -d * .3f, d * .1f }) b.Box(x, 0, z, .1f, h, .1f, Steel);
                b.Box(x, h * .5f, -d * .1f, .5f, .08f, d * .5f, Plank).Box(x, h * .9f, -d * .1f, .5f, .08f, d * .5f, Plank);
            }
            Solid("canteiro", b.M, at);
        }

        void Truck(string model, float x, float z, float yaw, float size, Transform at) => Prop("Cenario/" + model, x, z, yaw, size, at);

        Veiculo Bus(Transform at, float x, float z, float yaw, Color color, int seats = 10, int people = 0)
        {
            var v = new Veiculo(new Car { Id = 90, Color = 0, Capacity = seats, Length = seats == 10 ? 3 : 2 }, at);
            v.Paint(color, false, 1);
            v.Fill(people, Color.white);
            v.HideArrow();
            v.Place(new Vector3(x, 0, z), yaw);
            return v;
        }

        static readonly Color[] PaintA = { new Color(.95f, .46f, .1f), new Color(.95f, .95f, .95f), new Color(.15f, .4f, .85f) };

        /// <summary>O padrão escolhido na oficina de pintura, como um adesivo por cima do veículo.</summary>
        void Pattern(Peca b, float x, float z, float y, float w, float l)
        {
            int style = Style(Pick.Paint);
            if (style == 1) foreach (int s in new[] { -1, 1 }) b.Box(x + s * w * .16f, y, z, w * .14f, .05f, l, White);
            else if (style == 2) { for (int i = 0; i < 12; i++) if ((i / 2 + i) % 2 == 0) b.Box(x + (i % 2 - .5f) * w * .36f, y, z - l / 2 + (i / 2 + .5f) * l / 6, w * .36f, .05f, l / 6, Malha.Fixed(.08f, .08f, .09f)); }
            else for (int i = 0; i < 5; i++) b.Ball(x + (i - 2) * w * .2f, y, z - l * .3f + i % 2 * l * .14f, w * .2f, .08f, l * (.4f + i % 2 * .2f), i % 2 == 0 ? Orange : Yellow, .04f);
        }

        /// <summary>Um projeto de restauração em quatro estados: sucata, lataria, montado e pintado.</summary>
        void Restored(Peca b, Project p, float x, float z, float yaw, Transform at, float size = 1)
        {
            float part = progress.Points(p) / (float)p.Need;
            string[] models = { "Cenario/caminhao", null, "Cenario/empilhadeira", "Cenario/viatura" };
            bool done = part >= 1;
            var rust = part < .34f ? new Color(.55f, .38f, .28f) : part < .67f ? new Color(.62f, .6f, .58f) : done ? Color.white : new Color(.86f, .84f, .8f);
            if (p.No == 1) Bus(at, x, z, yaw, done ? new Color(1, .74f, .1f) : rust, 10).Go.transform.localScale = Vector3.one * size * .8f;
            else Prop(models[p.No], x, z, yaw, (p.No == 0 ? .62f : p.No == 2 ? 1 : .8f) * size, at, rust);
            if (part < .67f) { b.Ball(x - 1.1f, .14f, z - 1.1f, .6f, .24f, .6f, Iron, .12f); b.Box(x + 1, 0, z - 1.2f, .6f, .35f, .4f, Red); }
            if (part < .34f) for (int i = 0; i < 4; i++) b.Box(x + Roll(-1.2f, 1.2f), 0, z + Roll(-1.2f, -.4f), .35f, .12f, .35f, Malha.Fixed(.48f, .28f, .17f), Roll(0, 90));
            if (done) b.Box(x, 0, z, 2.5f, .1f, 2.9f, Malha.Fixed(.86f, .82f, .70f), yaw);
        }

        // ---------------------------------------------------------------- cada construção pronta

        /// <summary>open: já inaugurada. Antes disso faltam os enfeites e as pessoas.</summary>
        void Finish(Mark mark, Peca b, Transform at, bool open)
        {
            switch (mark.Shape)
            {
                // ---------------- bairro residencial
                case Shape.Street:
                    foreach (int s in new[] { -1, 1 })
                    {
                        // Duas casinhas geminadas e um varal entre elas e o muro.
                        b.At(s * 6.1f, .2f).Box(0, 0, 0, 3.4f, 1.9f, 2.1f, s < 0 ? Malha.Fixed(.90f, .72f, .52f) : Malha.Fixed(.62f, .76f, .72f)).Ends(1.9f, 3.4f, 2.1f, 1, s < 0 ? Malha.Fixed(.86f, .68f, .48f) : Malha.Fixed(.58f, .72f, .68f)).Gable(1.9f, 3.8f, 2.5f, 1.05f, Malha.Fixed(.62f, .28f, .20f));
                        b.Window(-1, .8f, -1.07f).Window(1, .8f, -1.07f).Door(0, -1.07f, s < 0 ? Blue : Red);
                        b.Flowers(s * -2.4f, -1, 1, 3, Red, Yellow, White);
                    }
                    b.At(0, 0).Pole(-7.9f, -1.5f, .05f, 1.5f, Wood).Pole(-4.6f, -1.5f, .05f, 1.5f, Wood).Box(-6.25f, 1.45f, -1.5f, 3.3f, .03f, .03f, White);
                    for (int i = 0; i < 5; i++) b.Box(-7.5f + i * .62f, .85f, -1.5f, .45f, .6f, .04f, new[] { Red, White, Blue, Yellow, White }[i]);
                    break;
                case Shape.House:
                {
                    int style = Style(Pick.Facade);
                    Color wall = style == 2 ? Malha.Fixed(.36f, .60f, .76f) : style == 3 ? Malha.Fixed(.72f, .38f, .27f) : Malha.Fixed(.98f, .80f, .42f), roof = style == 2 ? Malha.Fixed(.28f, .32f, .38f) : style == 3 ? Malha.Fixed(.34f, .30f, .28f) : Malha.Fixed(.66f, .28f, .18f);
                    b.Box(0, 0, .4f, 4.8f, 3, 3.2f, wall).Ends(3, 4.8f, 3.2f, 1.5f, wall * .95f).Gable(3, 5.3f, 3.8f, 1.6f, roof);
                    if (style == 3) for (int i = 0; i < 7; i++) b.Box(0, .3f + i * .4f, -1.22f, 4.82f, .05f, .03f, wall * .78f);
                    b.Window(-1.5f, 1.9f, -1.24f).Window(1.5f, 1.9f, -1.24f).Window(0, 2, -1.24f, .9f).Window(-1.5f, .7f, -1.24f).Window(1.5f, .7f, -1.24f).Door(0, -1.24f, style == 2 ? Yellow : style == 3 ? Leaf : Blue);
                    b.Box(0, 1.75f, -1.8f, 2.2f, .12f, 1.2f, roof).Pole(-.95f, -2.25f, .06f, 1.75f, White).Pole(.95f, -2.25f, .06f, 1.75f, White);
                    b.Box(1.7f, 3.4f, .9f, .55f, 1.5f, .55f, roof * .8f);
                    if (open) b.Flowers(-1.8f, -2, 1.5f, 4, Red, White).Flowers(1.8f, -2, 1.5f, 4, Yellow, White).Ball(0, 1.6f, -1.9f, .22f, .22f, .22f, b.Lamp);
                    break;
                }
                case Shape.Plaza: Reunion(b, at, open); break;
                case Shape.Garden: CommunityGarden(b, at); break;
                case Shape.Hall:
                    b.Box(0, 0, .5f, 5.4f, 2.6f, 3.2f, Malha.Fixed(.88f, .84f, .74f)).Ends(2.6f, 5.4f, 3.2f, 1.3f, Malha.Fixed(.84f, .80f, .70f)).Gable(2.6f, 5.9f, 3.8f, 1.35f, Malha.Fixed(.24f, .48f, .50f));
                    b.Door(0, -1.14f, Malha.Fixed(.24f, .48f, .50f), 1.3f, 1.7f).Box(0, 2.1f, -1.2f, 2, .4f, .1f, Orange);
                    // O mural: um retrato para cada história.
                    for (int i = 0; i < 12; i++)
                        foreach (int s in new[] { -1, 1 })
                            if (i < 6) b.Box(s * (1.15f + i % 3 * .6f), .55f + i / 3 * .75f, -1.16f, .5f, .62f, .05f, new[] { Red, Yellow, Blue, Leaf, White, Orange }[(i + (s > 0 ? 3 : 0)) % 6]).Ball(s * (1.15f + i % 3 * .6f), .92f + i / 3 * .75f, -1.2f, .24f, .26f, .06f, Malha.Fixed(.86f - i % 3 * .2f, .64f - i % 3 * .16f, .48f - i % 3 * .13f), .03f);
                    if (open) { Prop("Cenario/banco_praca", -1.7f, -2.2f, 0, .9f, at); Prop("Cenario/banco_praca", 1.7f, -2.2f, 0, .9f, at); }
                    break;
                case Shape.Stop:
                    foreach (float x in new[] { -2.2f, 0, 2.2f }) b.Box(x, 0, 1, .18f, 2.7f, .18f, Iron);
                    b.Box(0, 2.7f, .7f, 5.6f, .16f, 2.1f, Blue).Box(0, 2.86f, .7f, 5.2f, .06f, 1.8f, White).Box(0, 0, .9f, 5.6f, .22f, 2.2f, Stone).Box(0, .2f, 1.7f, 5, 1.5f, .1f, Glass);
                    b.Sign(-2.5f, 1.5f, -.5f, .9f, .9f, Blue, White);
                    Prop("Cenario/banco_praca", 1, 1.2f, 0, .85f, at);
                    if (open) Bus(at, .2f, -1.5f, 90, new Color(.98f, .72f, .12f), 10, 7).Go.transform.localScale = Vector3.one * .82f;
                    break;
                case Shape.Party:
                    b.Box(0, 0, .6f, 6.2f, .5f, 2.8f, Plank).Box(0, .5f, 1.9f, 6.2f, 2.6f, .16f, Malha.Fixed(.48f, .14f, .16f));
                    foreach (int s in new[] { -1, 1 }) b.Box(s * 3, .5f, 1.7f, .2f, 3.2f, .2f, Iron).Box(s * 2.2f, .5f, 1, .9f, 1.3f, .7f, Malha.Fixed(.10f, .10f, .12f)).Ball(s * 2.2f, 1.15f, .62f, .6f, .6f, .1f, Steel, .05f);
                    b.Sign(0, 2.1f, 1.75f, 3, .9f, Yellow, Red).Bulbs(-3, 1.7f, 3, 1.7f, 3.9f, 12, LampColor);
                    b.Flag(-3.8f, 0, 4.4f, Leaf, White).Flag(3.3f, 0, 4.4f, Leaf, White);
                    // Bandeirinhas e luzes por cima da rua inteira.
                    for (float z = -21; z < -2; z += 4) { b.Bulbs(-2, z, 2, z + 1, 3.1f, 8, LampColor); for (int i = 0; i < 7; i++) b.Box(-1.8f + i * .6f, 2.55f - (i % 6 == 0 ? 0 : .2f), z + .1f + i * .14f, .26f, .32f, .03f, new[] { Red, Yellow, Blue, Leaf }[(i + (int)Mathf.Abs(z)) % 4]); }
                    break;

                // ---------------- distrito industrial
                case Shape.Yard:
                    b.Box(0, 0, 2.3f, 6, 1.5f, .2f, Malha.Fixed(.56f, .34f, .25f)).Sign(0, 1.6f, 2.3f, 2.6f, .8f, Orange, White);
                    for (int i = 0; i < 4; i++) Restored(b, Region.Projects[i], i % 2 == 0 ? -1.6f : 1.5f, i < 2 ? .9f : -1.6f, i * 25 + 65, at, .9f);
                    break;
                case Shape.Shop:
                    Shed(b, 5.4f, 3, 3.2f, Malha.Fixed(.78f, .80f, .82f), Malha.Fixed(.20f, .44f, .62f));
                    for (int i = 0; i < 3; i++) b.Ball(-1.6f + i * .5f, .3f, -1.9f, .4f, .55f, .4f, new[] { Red, Yellow, Blue }[i], .15f).Ball(1.3f + i * .45f, 2.5f, -1.5f, .3f, .3f, .1f, new[] { Red, Yellow, Blue }[i], .05f);
                    if (open) { Bus(at, .3f, -.9f, 90, new Color(.2f, .7f, .65f), 6).Go.transform.localScale = Vector3.one * .78f; Pattern(b, .3f, -.9f, 1.86f, 1.1f, 2.1f); }
                    break;
                case Shape.Recycle:
                    Shed(b, 3, 3.4f, 2.8f, Malha.Fixed(.50f, .62f, .44f), Malha.Fixed(.32f, .40f, .30f), -1.5f);
                    b.Box(1.2f, .7f, -.6f, 3.6f, .18f, .9f, Iron);
                    foreach (float x in new[] { -.3f, 1.2f, 2.7f }) b.Box(x, 0, -.6f, .14f, .7f, .8f, Steel);
                    b.Ball(2.3f, .3f, 1.3f, 1.3f, .7f, 1, Malha.Fixed(.55f, .36f, .24f), .3f);
                    Truck("cacamba", 2, 1.5f, 90, .7f, at);
                    break;
                case Shape.Convoy:
                    b.Box(0, 0, 1.9f, 6, .8f, .2f, Stone).Sign(-2.3f, .9f, 1.9f, 1, .9f, Orange, White);
                    if (progress.MissionWon(Special.Convoy) || !open) Truck("caminhao", 1, .2f, 90, .8f, at);
                    else { b.Box(1, 0, .2f, 4.2f, .06f, 2, Yellow).Box(1, .03f, .2f, 3.9f, .06f, 1.7f, Iron); Prop("Cenario/cone", -1.3f, .9f, 0, .9f, at); Prop("Cenario/cone", 3, -.9f, 0, .9f, at); }
                    Truck("maquina", -2, -1.6f, 60, .5f, at);
                    break;
                case Shape.Power:
                    b.Box(.6f, 0, .6f, 4.2f, 2.6f, 2.8f, Malha.Fixed(.60f, .38f, .28f)).Box(.6f, 2.6f, .6f, 4.4f, .2f, 3, Iron).Windows(3, 1.3f, -.84f, 1.2f);
                    b.O = Vector3.zero;
                    foreach (float z in new[] { 1.4f, -.2f }) { for (int i = 0; i < 4; i++) b.Ball(-2.3f, .9f + i * 1.35f, z, 1 - i * .1f, 1.7f, 1 - i * .1f, i % 2 == 0 ? White : Red, .45f - i * .05f); }
                    for (int i = 0; i < 3; i++) b.Box(-.4f + i * 1.1f, 0, -1.7f, .7f, .9f, .6f, Steel).Ball(-.4f + i * 1.1f, 1.15f, -1.7f, .24f, .5f, .24f, b.Lit ? LampColor(i) : Steel, .1f);
                    Modelo("Refugio/gerador", 2.3f, -1.6f, 160, .7f, at);
                    break;
                case Shape.Showroom:
                    b.Box(0, 0, 0, 6, .18f, 4.8f, White).Box(0, 3.1f, .6f, 6, .2f, 3.4f, Iron).Box(0, .18f, 2.3f, 5.8f, 2.9f, .12f, Glass);
                    foreach (int s in new[] { -1, 1 }) b.Box(s * 2.85f, 0, -1, .16f, 3.1f, .16f, Iron);
                    b.Sign(0, 3.3f, -.9f, 2.8f, .6f, Red, White);
                    for (int i = 0; i < 4; i++) if (progress.ProjectDone(Region.Projects[i])) Restored(b, Region.Projects[i], i % 2 == 0 ? -1.5f : 1.5f, i < 2 ? 1.1f : -1.2f, 125 + i * 20, at, .8f); else b.Box(i % 2 == 0 ? -1.5f : 1.5f, .18f, i < 2 ? 1.1f : -1.2f, 1.9f, .2f, 1.5f, Stone);
                    break;
                case Shape.Factory:
                    b.Box(0, 0, .8f, 12, 2.6f, 4, Malha.Fixed(.66f, .42f, .31f));
                    for (int i = 0; i < 5; i++) { b.Box(-4.8f + i * 2.4f, 2.6f, 1.2f, 2.3f, .9f, 3, Malha.Fixed(.62f, .39f, .29f)); b.M.Box(b.O + new Vector3(-4.8f + i * 2.4f, 3.55f, .6f), new Vector3(2.3f, .14f, 3.4f), Steel, Quaternion.Euler(-16, 0, 0)); }
                    b.Windows(4, 1.1f, -1.24f, 1.5f, 1, .9f).Box(3.9f, 0, -1.24f, 2.6f, 2.2f, .1f, Iron);
                    foreach (float x in new[] { -5.2f, -4 }) for (int i = 0; i < 4; i++) b.Ball(x, 1.2f + i * 1.4f, 2, .8f, 1.7f, .8f, i % 2 == 0 ? Malha.Fixed(.70f, .36f, .26f) : White, .38f);
                    b.Box(0, .5f, -2.2f, 8, .2f, 1, Iron);
                    for (int i = 0; i < 5; i++) b.Box(-3.2f + i * 1.6f, 0, -2.2f, .14f, .5f, .9f, Steel);
                    if (open) { var v = Bus(at, 3.6f, -2.3f, 90, new Color(.9f, .22f, .16f), 4); v.Place(new Vector3(3.6f, .15f, -2.3f), 90); Pattern(b, 3.1f, -2.3f, 1.16f, 1, .9f); b.Flag(-6, -2, 4.6f, Orange, Iron); }
                    break;
                default: FinishMore(mark, b, at, open); break;
            }
            b.O = Vector3.zero;
        }

        /// <summary>Galpão com a frente aberta e telhado inclinado.</summary>
        void Shed(Peca b, float w, float h, float d, Color wall, Color roof, float x = 0)
        {
            b.Box(x, 0, d / 2, w, h, .16f, wall).Box(x - w / 2, 0, 0, .16f, h, d, wall * .9f).Box(x + w / 2, 0, 0, .16f, h, d, wall * .9f);
            b.M.Box(b.O + new Vector3(x, h + .2f, .5f), new Vector3(w + .5f, .16f, d - .4f), roof, Quaternion.Euler(-9, 0, 0));
            b.Box(x, h - .35f, -d / 2 + .5f, w, .35f, .1f, roof);
            for (int i = 0; i < 3; i++) b.Ball(x + (i - 1) * w * .3f, h - .3f, -d / 2 + .3f, .24f, .24f, .24f, b.Lit ? b.Lamp : Steel);
        }

        GameObject Modelo(string path, float x, float z, float yaw, float size, Transform at, Color? tint = null) => Prop(path, x, z, yaw, size, at, tint);

        void Reunion(Peca b, Transform at, bool open)
        {
            Floor("concrete_pavers", new Color(1.35f, 1.28f, 1.16f), .2f, 0, 0, 9.4f, 7.2f, .045f, at);
            for (int i = 0; i < 20; i++) { float a = i * Mathf.PI / 10; b.Box(Mathf.Cos(a) * 2.5f, 0, Mathf.Sin(a) * 2, .7f, .16f, .3f, Stone, -a * Mathf.Rad2Deg + 90); }
            b.Box(0, 0, .2f, 2.4f, .25f, 2.4f, Stone).Box(0, .25f, .2f, 1.8f, .25f, 1.8f, White);
            switch (Style(Pick.Square))
            {
                case 2: // arco de lanternas
                    foreach (int s in new[] { -1, 1 }) b.Box(s * 1.5f, 0, .2f, .24f, 3, .24f, Wood);
                    for (int i = 0; i <= 8; i++) { float a = Mathf.PI * i / 8; b.Ball(Mathf.Cos(a) * 1.5f, 3 + Mathf.Sin(a) * .8f, .2f, .42f, .5f, .42f, b.Lit ? LampColor(i) : Orange, .2f); }
                    b.Box(0, .5f, .2f, .9f, 1.1f, .2f, Stone).Sign(0, .7f, .05f, .8f, .7f, Gold, Iron);
                    break;
                case 3: // sino
                    foreach (int s in new[] { -1, 1 }) b.Box(s * .85f, .5f, .2f, .2f, 2.7f, .2f, Wood);
                    b.Box(0, 3.1f, .2f, 2.1f, .22f, .3f, Wood).Ball(0, 2.35f, .2f, 1, .9f, 1, Gold, .4f).Ball(0, 1.98f, .2f, 1.25f, .22f, 1.25f, Gold, .1f).Ball(0, 1.75f, .2f, .22f, .3f, .22f, Iron);
                    b.Gable(3.3f, 2.3f, .9f, .4f, Malha.Fixed(.62f, .28f, .20f));
                    break;
                default: // árvore dos nomes
                    b.Pole(0, .2f, .22f, 2.2f, Wood);
                    for (int i = 0; i < 7; i++) { float a = i * .9f; b.Ball(Mathf.Cos(a) * .8f * (i > 0 ? 1 : 0), 2.9f + (i % 3) * .35f, .2f + Mathf.Sin(a) * .7f, 1.5f, 1.2f, 1.4f, Leaf * (1 + i % 3 * .12f), .6f); }
                    for (int i = 0; i < 12; i++) { float a = i * 2.4f; b.Box(Mathf.Cos(a) * 1.3f, 2 + i % 4 * .28f, .2f + Mathf.Sin(a) * 1.1f - .2f, .16f, .34f, .03f, i % 3 == 0 ? White : i % 3 == 1 ? Yellow : Red, i * 30); }
                    break;
            }
            foreach (int s in new[] { -1, 1 })
            {
                b.Flowers(s * 3.5f, 2.6f, 2, 5, Red, Yellow, White).Flowers(s * 3.5f, -2.6f, 2, 5, White, Blue, Yellow);
                Prop("Cenario/banco_praca", s * 3.4f, .2f, s * -90, .9f, at);
            }
            b.Bulbs(-4.4f, 3.2f, 4.4f, 3.2f, 3.4f, 16, LampColor).Bulbs(-4.4f, -3.2f, 4.4f, -3.2f, 3.4f, 16, LampColor);
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) b.Box(x * 4.4f, 0, z * 3.2f, .12f, 3.4f, .12f, Iron);
            if (open) b.Box(0, .52f, -.78f, 1.3f, .6f, .1f, Gold).Box(0, .74f, -.85f, .9f, .1f, .05f, Iron).Box(0, .92f, -.85f, .6f, .1f, .05f, Iron);
        }

        void CommunityGarden(Peca b, Transform at)
        {
            Floor("leafy_grass", new Color(1, 1.05f, .8f), .25f, 0, 0, 6, 5.6f, .04f, at);
            int style = Style(Pick.Garden);
            for (float x = -2.9f; x < 3; x += .48f) b.Box(x, 0, -2.6f, .16f, .6f, .07f, White);
            b.Box(0, .35f, -2.6f, 5.9f, .09f, .09f, White);
            if (style == 1) for (int r = 0; r < 4; r++) b.Flowers(r % 2 == 0 ? -1.5f : 1.5f, r < 2 ? 1.5f : -.9f, 2.4f, 6, r % 2 == 0 ? Red : Blue, Yellow, White);
            else if (style == 2)
                for (int r = 0; r < 3; r++)
                {
                    b.Box(0, 0, -1.3f + r * 1.5f, 5, .26f, .8f, Wood).Box(0, .04f, -1.3f + r * 1.5f, 4.8f, .26f, .66f, Dirt);
                    for (int i = 0; i < 8; i++) b.Ball(-2.1f + i * .6f, .45f, -1.3f + r * 1.5f, .42f, r == 1 ? .6f : .38f, .42f, r == 2 ? Orange : Leaf * (1 + i % 2 * .25f), .18f);
                }
            else
                foreach (var (x, z) in new[] { (-1.8f, 1.2f), (1.8f, 1.4f), (-1.6f, -1), (1.7f, -.9f) })
                {
                    b.Pole(x, z, .12f, 1.1f, Wood).Ball(x, 1.8f, z, 1.7f, 1.5f, 1.6f, Leaf, .7f);
                    for (int i = 0; i < 8; i++) { float a = i * .8f; b.Ball(x + Mathf.Cos(a) * .8f, 1.6f + i % 3 * .25f, z - .3f + Mathf.Sin(a) * .65f, .24f, .24f, .24f, i % 2 == 0 ? Red : Orange); }
                }
            b.Box(0, 0, .2f, .5f, .5f, .5f, Stone).Ball(0, .6f, .2f, .8f, .2f, .8f, Stone, .1f).Ball(0, .68f, .2f, .6f, .12f, .6f, Water, .05f);
        }

        // ---------------------------------------------------------------- pequenos movimentos

        float nextSmoke;
        void Animate(float now)
        {
            if (now < nextSmoke) return;
            nextSmoke = now + .5f;
            if (Region.No == 2 && Done(1)) effects.Add("brilho", new Vector3(-4, 5, 2.5f), new Vector3(.25f, .9f, 0), new Color(.85f, .85f, .85f, .28f), 2.4f, .5f, 3);
            if (Region.No == 3 && Done(11)) effects.Add("brilho", new Vector3(-8, 6.3f, 18), new Vector3(.3f, 1, 0), new Color(.9f, .9f, .92f, .3f), 2.6f, .8f, 3);
            if (Region.No == 3 && Done(13)) effects.Add("brilho", new Vector3(-4.6f, 6.6f, 28), new Vector3(.3f, 1, 0), new Color(.9f, .9f, .92f, .3f), 2.6f, .8f, 3);
        }

        // ---------------------------------------------------------------- filmes

        /// <summary>Uma cena com ônibus e gente. O prêmio já foi salvo antes dela: pular ou fechar no meio não muda nada.</summary>
        sealed class Filme
        {
            public Mark Mark;
            public float Start, Seconds;
            public Veiculo Bus;
            public readonly List<Vizinho> Cast = new List<Vizinho>();
            public int Step;
            public float Look = -4.5f, Deep = 20;
        }
        Filme film;
        public bool Filming => film != null;
        public float FilmTime => film == null ? 0 : Now - film.Start;

        /// <summary>O último ônibus chega à praça, a família se encontra e as luzes acendem.</summary>
        public void PlayReunion(Mark mark)
        {
            EndFilm();
            people.ForEach(v => v.Still = true);
            film = new Filme { Mark = mark, Start = Now, Seconds = 9.5f, Bus = Bus(scene, 0, South - 9, 0, new Color(.98f, .72f, .12f), 10, 9) };
            var p = Places[mark.No];
            var mother = Add("Female_Adult_02", new Vector3(.9f, 0, p.z - 4.4f));
            mother.Who.RestYaw = 200;
            film.Cast.Add(mother);
            Fit(view);
            Sound("motor");
        }

        public float FilmSeconds => film == null ? 1 : film.Seconds;
        public void Film(Mark mark) { if (mark.Level == 1000) PlayFinale(mark); else PlayReunion(mark); }

        public void EndFilm()
        {
            if (film == null) return;
            if (film.Bus != null) UnityEngine.Object.Destroy(film.Bus.Go);
            foreach (var v in convoy) UnityEngine.Object.Destroy(v.Go);
            convoy.Clear();
            foreach (var v in film.Cast) v.Still = false;
            people.ForEach(v => v.Still = false);
            film = null;
            Fit(view);
        }

        void UpdateFilm(float now, float dt)
        {
            if (film == null) return;
            if (film.Mark.Level == 1000) { UpdateFinale(now, dt); return; }
            float t = now - film.Start, stop = Places[film.Mark.No].z - 8.6f;
            float way = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / 3.2f));
            film.Bus.Place(new Vector3(-.35f, 0, Mathf.Lerp(South - 9, stop, way)), 0);
            if (film.Step == 0 && t > 3.3f)
            {
                film.Step = 1;
                Sound("porta");
                film.Bus.Fill(6, Color.white);
                var models = new[] { ("Female_Adult_05", true), ("Male_Adult_14", false), ("Male_Adult_02", true) };
                for (int i = 0; i < 3; i++)
                {
                    var v = Add(models[i].Item1, new Vector3(1.1f, 0, stop + 1.8f - i * 1.3f), models[i].Item2);
                    v.Still = true;
                    v.Who.Speed = i == 1 ? 1.7f : 3.4f;
                    v.Who.Target = film.Cast[0].Who.Position + new Vector3(i == 0 ? -.75f : i == 1 ? 0 : .75f, 0, i == 1 ? -1 : -.55f);
                    v.Who.RestYaw = i == 0 ? 50 : i == 1 ? 0 : 310;
                    film.Cast.Add(v);
                }
            }
            if (film.Step == 1 && t > 5.4f)
            {
                film.Step = 2;
                Sound("vitoria");
                effects.Burst(film.Cast[0].Who.Position + Vector3.up * 2.4f, 26, new Color(1, .45f, .6f), 5);
                var p = Places[film.Mark.No];
                Glow(p.x, p.z, 14, new Color(1, .82f, .5f, .55f));
                Party(6);
            }
            if (t > film.Seconds) EndFilm();
        }
    }
}
