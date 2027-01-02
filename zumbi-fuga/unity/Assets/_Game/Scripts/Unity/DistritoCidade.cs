using System.Collections.Generic;
using FugaLotada.Core;
using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>As construções da base militar até o coração da cidade, os moradores com nome e o encerramento.</summary>
    sealed partial class Distrito
    {
        static readonly Color Army = Malha.Fixed(.38f, .44f, .30f), ArmyRoof = Malha.Fixed(.28f, .33f, .23f), Lab = Malha.Fixed(.90f, .94f, .97f), Cyan = Malha.Fixed(.25f, .78f, .88f), Brick = Malha.Fixed(.66f, .34f, .25f),
            Cream = Malha.Fixed(.95f, .88f, .74f), Roof = Malha.Fixed(.60f, .26f, .18f), Concrete = Malha.Fixed(.72f, .74f, .76f), Dark = Malha.Fixed(.12f, .13f, .15f), Bloom = Malha.Fixed(.95f, .45f, .65f);

        /// <summary>Prédio de telhado reto com janelas em toda a frente.</summary>
        static void Block(Peca b, float x, float z, float w, float h, float d, Color wall, Color trim, int floors, int cols)
        {
            b.Box(x, 0, z, w, h, d, wall).Box(x, h, z, w + .25f, .22f, d + .25f, trim);
            var o = b.O;
            b.O += new Vector3(x, 0, 0);
            for (int f = 0; f < floors; f++) b.Windows(cols, (f + .35f) * h / floors + (f == 0 && floors == 1 ? .2f : 0), z - d / 2 - .05f, w / cols, w / cols * .58f, h / floors * .46f);
            b.O = o;
        }

        static readonly Color[] CrestColors = { Malha.Fixed(.95f, .55f, .12f), Malha.Fixed(.20f, .48f, .80f), Malha.Fixed(.70f, .16f, .20f) };

        /// <summary>O brasão escolhido: ônibus, portão aberto ou estrela.</summary>
        void Crest(Peca b, float x, float y, float z, float size)
        {
            int style = Style(Pick.Crest);
            b.Ball(x, y, z, size, size * 1.1f, .12f, CrestColors[style - 1], .06f);
            float s = size;
            if (style == 1) b.Box(x, y - s * .2f, z - .1f, s * .6f, s * .36f, .08f, White).Ball(x - s * .17f, y - s * .2f, z - .14f, s * .16f, s * .16f, .08f, Dark).Ball(x + s * .17f, y - s * .2f, z - .14f, s * .16f, s * .16f, .08f, Dark);
            else if (style == 2) foreach (int k in new[] { -1, 1 }) b.Box(x + k * s * .24f, y - s * .3f, z - .1f, s * .12f, s * .6f, .08f, White).Box(x + k * s * .12f, y + s * .2f, z - .1f, s * .3f, s * .1f, .08f, White);
            else for (int i = 0; i < 5; i++) { float a = Mathf.PI / 2 + i * Mathf.PI * 2 / 5; b.M.Box(b.O + new Vector3(x + Mathf.Cos(a) * s * .18f, y + Mathf.Sin(a) * s * .18f, z - .1f), new Vector3(s * .34f, s * .15f, .08f), White, Quaternion.Euler(0, 0, a * Mathf.Rad2Deg)); }
        }

        Color EscortColor => Style(Pick.Escort) == 1 ? new Color(1, .5f, .1f) : Style(Pick.Escort) == 2 ? new Color(.96f, .96f, .96f) : new Color(.15f, .42f, .85f);

        void Gateway(Peca b, float x, float z, float w, float h)
        {
            int style = Style(Pick.Gate);
            Color c = style == 1 ? Wood : style == 2 ? Steel : Gold, panel = style == 1 ? Plank : style == 2 ? Malha.Fixed(.40f, .46f, .52f) : Malha.Fixed(.86f, .60f, .16f);
            foreach (int s in new[] { -1, 1 })
            {
                b.Box(x + s * w / 2, 0, z, .7f, h, .8f, c).Ball(x + s * w / 2, h + .3f, z, .6f, .6f, .6f, b.Lit ? b.Lamp : Steel);
                // As folhas ficam abertas.
                b.Box(x + s * (w / 2 - .25f), .1f, z - 1.1f, .16f, h * .72f, 2, panel);
                for (int i = 0; i < 3; i++) b.Box(x + s * (w / 2 - .36f), .5f + i * h * .22f, z - 1.1f, .08f, .14f, 2, c);
            }
            b.Box(x, h - .2f, z, w + .7f, .6f, .6f, c);
        }

        void Countdown(Transform at)
        {
            var b = new Peca { Lit = true, Lamp = LampColor(0) };
            int lit = Mathf.Clamp(Won - 990, 0, 10);
            // Dez lanternas: cada vitória acende mais uma.
            for (int i = 0; i < 10; i++)
            {
                float x = -1.5f + i % 5 * .75f, z = i / 5 * 1.3f - .6f;
                b.Box(x, 0, z, .1f, 1.5f, .1f, Wood).Ball(x, 1.7f, z, .5f, .6f, .5f, i < lit ? LampColor(i) : Malha.Fixed(.34f, .34f, .38f), .2f).Box(x, 2, z, .34f, .08f, .34f, Dark);
                if (i < lit && night) Glow(x, z, 2.6f, new Color(1, .8f, .45f, .4f), at);
            }
            // E põe um detalhe na grande praça, que fica ao lado.
            b.O = new Vector3(-6.6f, 0, 6.6f);
            if (lit > 0) b.Flowers(-4, -2.4f, 2.2f, 5, Red, Yellow);
            if (lit > 1) b.Flowers(4, -2.4f, 2.2f, 5, White, Blue);
            if (lit > 2) b.Flowers(-4, 2.4f, 2.2f, 5, Yellow, White);
            if (lit > 3) b.Flowers(4, 2.4f, 2.2f, 5, Red, White);
            if (lit > 4) b.Bulbs(-5, -2.9f, 5, -2.9f, 3.6f, 16, LampColor);
            if (lit > 5) b.Bulbs(-5, 2.9f, 5, 2.9f, 3.6f, 16, LampColor);
            if (lit > 6) { Prop("Cenario/banco_praca", -6.6f - 2.6f, 6.6f - 2.2f, 0, .9f, at); Prop("Cenario/banco_praca", -6.6f + 2.6f, 6.6f - 2.2f, 0, .9f, at); }
            if (lit > 7) b.Flag(-5.2f, 0, 4.4f, Orange, White).Flag(4.2f, 0, 4.4f, Orange, White);
            if (lit > 8) for (int i = 0; i < 12; i++) b.Box(-4.9f + i * .88f, 2.7f, -2.95f, .36f, .42f, .03f, new[] { Red, Yellow, Blue, Leaf }[i % 4]);
            Solid("contagem", b.M, at);
        }

        void FinishMore(Mark mark, Peca b, Transform at, bool open)
        {
            switch (mark.Shape)
            {
                // ---------------- base militar
                case Shape.Command:
                    Block(b, 0, .6f, 5.2f, 2.6f, 3, Army, ArmyRoof, 1, 4);
                    b.Door(0, -.95f, ArmyRoof).Pole(1.6f, .8f, .08f, 5, Iron).Ball(1.6f, 5, .8f, .3f, .3f, .3f, b.Lit ? Red : Steel);
                    for (int i = 0; i < 3; i++) b.Box(1.6f, 3.4f + i * .5f, .8f, 1.2f - i * .3f, .06f, .06f, Steel);
                    b.Flag(-2.3f, -1.6f, 4.2f, Army, Yellow).Sign(0, 1.9f, -1, 1.8f, .6f, Yellow, Dark);
                    if (progress.MissionWon(Special.RouteHill)) { b.Box(-1.6f, 2.8f, .6f, 1.5f, .9f, 1.5f, Plank).Gable(3.7f, 1.9f, 1.9f, .5f, ArmyRoof); } // o posto do morro
                    if (progress.MissionWon(Special.RouteRiver)) { b.Box(1.6f, 0, -2.3f, 2, .1f, 1.3f, Water).Ball(1.6f, .3f, -2.3f, 1.7f, .5f, .7f, Plank, .2f).Pole(1.6f, -2.3f, .04f, 1.3f, Wood); } // o cais
                    break;
                case Shape.Garage:
                    Shed(b, 5.6f, 3, 3.6f, Army, ArmyRoof);
                    Bus(at, -1.3f, -.7f, 180, EscortColor, 6).Go.transform.localScale = Vector3.one * .85f;
                    Bus(at, 1.3f, -.7f, 180, EscortColor, 4).Go.transform.localScale = Vector3.one * .85f;
                    if (Style(Pick.Escort) == 2) b.Box(-1.3f, 1.95f, -1, .9f, .05f, .3f, Red).Box(-1.3f, 1.95f, -1, .3f, .05f, .9f, Red);
                    break;
                case Shape.Corridor:
                    b.Box(-2.4f, 0, 0, .25f, 1.2f, 4.6f, Concrete).Box(2.4f, 0, 0, .25f, 1.2f, 4.6f, Concrete).Box(0, .02f, 0, 4.4f, .06f, 4.6f, Dark);
                    for (int i = 0; i < 5; i++) b.Box(0, .06f, -2 + i, .2f, .04f, .5f, Yellow);
                    Gateway(b, 0, 1.8f, 3.6f, 2.8f);
                    if (progress.MissionWon(Special.Corridor)) Truck("ambulancia", 0, -.6f, 180, .7f, at); else Prop("Cenario/barreira", 0, .2f, 0, .8f, at);
                    break;
                case Shape.Training:
                    b.Box(0, .02f, 0, 5.4f, .05f, 4.8f, Malha.Fixed(.55f, .50f, .40f));
                    for (int i = 0; i < 3; i++) { b.Box(-1.8f + i * 1.8f, .06f, .6f, 1.3f, .04f, 2.2f, White).Box(-1.8f + i * 1.8f, .08f, .6f, 1.1f, .04f, 2, Dark); }
                    for (int i = 0; i < 5; i++) Prop("Cenario/cone", -2.2f + i * 1.1f, -1.6f + i % 2 * .5f, i * 50, .8f, at);
                    b.Sign(-2.4f, 1, 2.3f, 1, .9f, Yellow, Dark).Sign(0, 1, 2.3f, 1, .9f, Blue, White).Sign(2.4f, 1, 2.3f, 1, .9f, Red, White);
                    Bus(at, 0, .5f, 0, new Color(.95f, .8f, .2f), 4).Go.transform.localScale = Vector3.one * .7f;
                    break;
                case Shape.Helipad:
                    b.Ball(0, .08f, 0, 5.4f, .2f, 5.4f, Concrete, .1f + 2.5f).Ball(0, .12f, 0, 4.4f, .18f, 4.4f, Dark, 2.1f);
                    foreach (int s in new[] { -1, 1 }) b.Box(s * .7f, .14f, 0, .3f, .1f, 2.2f, White);
                    b.Box(0, .14f, 0, 1.2f, .1f, .3f, White);
                    for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; b.Ball(Mathf.Cos(a) * 2.6f, .25f, Mathf.Sin(a) * 2.6f, .22f, .22f, .22f, b.Lit ? LampColor(i) : Steel); }
                    if (open) Prop("Cenario/helicoptero", 0, 0, 205, .62f, at);
                    break;
                case Shape.Outpost:
                    Prop("Refugio/torre", 0, .4f, 180, .95f, at);
                    for (int i = 0; i < 4; i++) b.Ball(-1.9f + i * 1.25f, .3f, -1.9f, 1.1f, .5f, .6f, Malha.Fixed(.70f, .62f, .44f), .2f);
                    b.Flag(1.9f, 1.2f, 3.8f, Orange, White);
                    Prop("Cenario/tenda", -2, 1.4f, 150, .6f, at);
                    break;
                case Shape.Parade:
                    b.Box(0, 0, 2, 7, .6f, 1.8f, Plank).Box(0, .6f, 2.8f, 7, 2.4f, .16f, Army).Sign(0, 1.7f, 2.65f, 2.6f, 1, Yellow, Army);
                    for (int i = 0; i < 6; i++) b.Flag(-4.6f + i * 1.75f, 3.2f, 4.4f, i % 2 == 0 ? Army : Orange, White);
                    b.Ball(0, 2.25f, 2.55f, .8f, .8f, .1f, Gold, .05f);
                    if (open) { Bus(at, -3, -.6f, 90, EscortColor, 6).Go.transform.localScale = Vector3.one * .85f; Bus(at, 0, -.6f, 90, EscortColor, 4).Go.transform.localScale = Vector3.one * .85f; Truck("viatura", 2.8f, -.6f, 90, .75f, at); }
                    b.Bulbs(-5, 1, 5, 1, 4.4f, 16, LampColor);
                    break;

                // ---------------- centro de pesquisa
                case Shape.Lab:
                    Block(b, 0, .6f, 5.2f, 3.2f, 3.2f, Lab, Cyan, 2, 5);
                    b.Door(0, -1.1f, Cyan, 1.1f).Ball(-1.4f, 3.6f, .6f, 1.6f, 1, 1.6f, Glass, .5f);
                    int studies = 0;
                    for (int i = 0; i < Progress.Researches; i++) if (progress.ResearchDone(i) == Progress.ResearchSteps) studies++;
                    for (int i = 0; i < 3; i++) b.Ball(.4f + i * .7f, 3.7f, .1f, .4f, .8f, .4f, i < studies ? new[] { Leaf, Orange, Cyan }[i] : Steel, .18f); // um frasco por pesquisa pronta
                    break;
                case Shape.Sensors:
                    b.Box(0, .02f, 0, 5.4f, .08f, 4.6f, Lab);
                    for (int i = 0; i < 8; i++) { float h = .6f + i * .28f; b.Box(-2.3f + i * .66f, 0, .6f, .42f, h, .42f, Dark).Ball(-2.3f + i * .66f, h + .2f, .6f, .46f, .46f, .46f, b.Lit ? i < 3 ? Leaf : i < 6 ? Yellow : Red : Steel); }
                    b.Ball(-1.6f, .6f, -1.5f, .9f, 1, .5f, Cyan, .2f).Ball(0, .5f, -1.5f, .8f, .8f, .5f, Yellow, .2f).Ball(1.6f, .6f, -1.5f, .9f, 1, .5f, Red, .2f);
                    break;
                case Shape.Greenhouse:
                    Prop("Refugio/estufa", 0, .5f, 180, .95f, at);
                    b.Flowers(-1.7f, -2, 1.8f, 4, Bloom, White).Flowers(1.7f, -2, 1.8f, 4, Yellow, Bloom);
                    break;
                case Shape.Weather:
                    Block(b, -1, .8f, 3, 2.2f, 2.6f, Lab, Blue, 1, 3);
                    b.Pole(1.7f, .6f, .09f, 5, Steel).Box(1.7f, 4.6f, .6f, 1.6f, .07f, .07f, Steel);
                    foreach (int s in new[] { -1, 1 }) b.Ball(1.7f + s * .8f, 4.65f, .6f, .36f, .36f, .36f, Red);
                    b.Ball(-1, 3.1f, .8f, 1.5f, 1.5f, 1.5f, White).Box(1.7f, 0, -1.6f, .9f, 1.2f, .7f, White);
                    for (int i = 0; i < 4; i++) b.Box(1.7f, .15f + i * .28f, -1.97f, .8f, .08f, .05f, Concrete);
                    break;
                case Shape.Silence:
                    b.Box(0, 0, .2f, 5, .5f, 4.4f, Concrete).Ball(0, .8f, .2f, 4.6f, 5.2f, 4.2f, Malha.Fixed(.56f, .70f, .84f), 2.1f).Box(0, 0, -2, 1.3f, 1.7f, .6f, Lab).Box(0, 0, -2.32f, .9f, 1.4f, .06f, Dark);
                    for (int i = 0; i < 6; i++) { float a = (i + .5f) * Mathf.PI / 3; b.Ball(Mathf.Cos(a) * 2.5f, .7f, .2f + Mathf.Sin(a) * 2.2f, .3f, .3f, .3f, b.Lit ? Cyan : Steel); }
                    if (progress.MissionWon(Special.Silence)) b.Ball(0, 3.7f, .2f, .6f, .6f, .6f, Gold);
                    break;
                case Shape.Simulation:
                    Block(b, 0, .9f, 5.2f, 2.8f, 2.8f, Lab, Orange, 1, 4);
                    for (int i = 0; i < 3; i++) b.Box(-1.6f + i * 1.6f, 0, -1.5f, .9f, 1.4f, .08f, Malha.Fixed(.55f, .66f, .42f)).Ball(-1.6f + i * 1.6f, 1.65f, -1.5f, .5f, .5f, .1f, Malha.Fixed(.48f, .60f, .38f), .05f).Box(-1.6f + i * 1.6f, 0, -1.3f, .1f, 1.2f, .4f, Plank); // zumbis de papelão
                    b.Door(0, -.55f, Orange);
                    break;
                case Shape.Workshop:
                    Shed(b, 5.2f, 3, 3.4f, Lab, Style(Pick.Gear) == 2 ? Malha.Fixed(.78f, .44f, .24f) : Style(Pick.Gear) == 3 ? Cyan : Steel);
                    b.Box(-1.2f, 0, -.6f, 2, .9f, .9f, Iron).Ball(-1.5f, 1.2f, -.6f, .6f, .6f, .6f, Style(Pick.Gear) == 2 ? Malha.Fixed(.90f, .52f, .28f) : Cyan);
                    Prop("Refugio/gerador", 1.4f, -.4f, 200, .6f, at);
                    Prop("Cenario/empilhadeira", 2, -2, 120, .7f, at);
                    break;
                case Shape.Archive:
                    b.Box(0, 0, .6f, 5.2f, 3, 3, Cream).Box(0, 3, .6f, 5.6f, .3f, 3.4f, Concrete).Ends(3.3f, 4.6f, 2.6f, .8f, Cream).Gable(3.3f, 5, 3, .8f, Malha.Fixed(.34f, .42f, .52f));
                    for (int i = 0; i < 5; i++) b.Ball(-2.2f + i * 1.1f, 1.4f, -1.35f, .34f, 2.8f, .34f, White, .15f);
                    b.Box(0, 0, -1.6f, 5, .2f, 1, Concrete).Door(0, -.95f, Wood, 1);
                    for (int i = 0; i < 3; i++) b.Box(2, .2f + i * .16f, -2, .8f - i * .1f, .15f, .55f, new[] { Red, Blue, Leaf }[i], i * 14);
                    break;
                case Shape.Observatory:
                    Block(b, 0, .8f, 5.6f, 2.4f, 4, Lab, Cyan, 1, 5);
                    b.Box(0, 2.6f, .8f, 4, 1, 3.2f, Lab).Ball(0, 3.8f, .8f, 4, 4, 3.6f, Concrete, 1.8f);
                    b.M.Box(b.O + new Vector3(.5f, 5.2f, -.6f), new Vector3(.6f, .6f, 3), Dark, Quaternion.Euler(-38, 14, 0));
                    b.Door(0, -1.25f, Cyan, 1.2f).Bulbs(-3.6f, -2, 3.6f, -2, 3, 12, LampColor).Pole(-3.6f, -2, .06f, 3, Iron).Pole(3.6f, -2, .06f, 3, Iron);
                    break;

                // ---------------- cidade fortificada
                case Shape.Avenue:
                    b.Box(0, .02f, 0, 5.6f, .05f, 2.2f, Dark);
                    for (int i = 0; i < 5; i++) b.Box(-2.2f + i * 1.1f, .06f, 0, .6f, .04f, .14f, Yellow);
                    b.Box(0, 0, 2.2f, 5.6f, 2.6f, .7f, Concrete).Box(0, 2.6f, 2.2f, 5.8f, .3f, 1, White);
                    for (int i = 0; i < 6; i++) b.Box(-2.5f + i, 2.9f, 2, .55f, .4f, .4f, Concrete);
                    Bus(at, 0, 0, 90, new Color(.85f, .25f, .2f), 10, 4).Go.transform.localScale = Vector3.one * .85f; // a linha 12
                    b.Sign(-2.4f, .9f, 1.7f, .9f, .9f, Red, White);
                    break;
                case Shape.Gate:
                    Gateway(b, 0, 0, 5.4f, 4.2f);
                    Crest(b, 0, 4.1f, -.35f, 1);
                    break;
                case Shape.Bridge:
                    b.Box(0, .02f, 0, 5.8f, .05f, 2.8f, Water).Box(0, .9f, 0, 5.8f, .22f, 1.7f, Dark);
                    foreach (int s in new[] { -1, 1 })
                    {
                        b.Box(s * 2, 0, 0, .5f, 3, 2, Red);
                        for (int i = 0; i < 9; i++) { float x = -2.7f + i * .675f; b.Box(x, 1.1f, s * .85f, .06f, 1.9f - Mathf.Abs(Mathf.Abs(x) - 2) * .9f, .06f, Steel); }
                        b.Box(0, 1.25f, s * .85f, 5.8f, .1f, .1f, Red);
                    }
                    if (open) Bus(at, .2f, 0, 90, new Color(.98f, .72f, .12f), 6, 5).Place(new Vector3(.2f, 1.1f, 0), 90);
                    break;
                case Shape.Transport:
                    Block(b, 0, 1.2f, 5.4f, 2.8f, 2.4f, Concrete, Yellow, 1, 4);
                    for (int i = 0; i < 3; i++)
                    {
                        var p = Region.Projects[i];
                        float x = -1.8f + i * 1.8f;
                        bool done = progress.ProjectDone(p);
                        var c = new[] { new Color(1, .75f, .15f), new Color(.25f, .6f, .95f), new Color(.95f, .38f, .3f) }[i];
                        b.Box(x, .02f, -1.3f, 1.5f, .06f, 2.4f, Dark).Sign(x, 2.3f, -.1f, 1.3f, .6f, done ? new Color(c.r, c.g, c.b, 0) : Steel, White);
                        if (done) Bus(at, x, -1.3f, 180, c, 6, 3).Go.transform.localScale = Vector3.one * .72f; else if (progress.Points(p) > 0) Prop("Cenario/cone", x, -1.4f, 0, .9f, at);
                    }
                    break;
                case Shape.Lights:
                    Block(b, -1.5f, .8f, 2.4f, 4.6f, 2.6f, Malha.Fixed(.30f, .34f, .46f), Cyan, 4, 3);
                    Block(b, 1.4f, .6f, 2.6f, 6, 2.6f, Malha.Fixed(.38f, .32f, .46f), Bloom, 5, 3);
                    b.Ball(1.4f, 6.5f, .6f, .4f, .4f, .4f, Red);
                    for (int i = 0; i < 4; i++) b.Box(-2.4f + i * 1.6f, 0, -1.9f, .1f, 1.9f, .1f, Iron).Ball(-2.4f + i * 1.6f, 2, -1.9f, .36f, .36f, .36f, progress.MissionWon(Special.Night) ? LampColor(i) : Steel);
                    break;
                case Shape.Trophies:
                    b.Ball(0, .1f, 0, 5.4f, .2f, 4.8f, Concrete, 2.3f);
                    for (int i = 0; i < Progress.Badges.Length; i++)
                    {
                        float a = i * Mathf.PI * 2 / 7 + .4f, x = i == 0 ? 0 : Mathf.Cos(a) * 1.9f, z = i == 0 ? .2f : Mathf.Sin(a) * 1.6f, h = i == 0 ? 1.2f : .7f;
                        bool on = Won >= Progress.Badges[i];
                        b.Box(x, .1f, z, .7f, h, .7f, White);
                        if (on) b.Ball(x, h + .65f, z, .56f, .7f, .56f, Gold, .25f).Box(x, h + .1f, z, .3f, .22f, .3f, Gold); // os pedestais vazios esperam
                    }
                    break;
                case Shape.Grid:
                    b.Box(0, 0, 1, 4.6f, 1.6f, 2, Brick).Box(0, 1.6f, 1, 4.8f, .2f, 2.2f, Iron);
                    foreach (float x in new[] { -1.9f, 0, 1.9f })
                    {
                        foreach (int s in new[] { -1, 1 }) b.M.Box(b.O + new Vector3(x + s * .3f, 2.9f, -.9f), new Vector3(.1f, 5.8f, .1f), Steel, Quaternion.Euler(0, 0, s * 4));
                        for (int i = 0; i < 3; i++) b.Box(x, 3.4f + i * .9f, -.9f, 1.5f - i * .3f, .08f, .08f, Steel);
                        b.Ball(x, 5.9f, -.9f, .36f, .36f, .36f, b.Lit ? LampColor(1) : Steel);
                    }
                    break;
                case Shape.Rescue:
                    Block(b, 0, .8f, 5.2f, 2.8f, 2.8f, White, Red, 1, 4);
                    b.Box(0, 2.9f, -.72f, .9f, .3f, .1f, Red).Box(0, 2.6f, -.72f, .3f, .9f, .1f, Red).Pole(2, 1, .08f, 4.6f, Iron).Ball(2, 4.6f, 1, .9f, .9f, .3f, White, .15f);
                    Truck("ambulancia", -1.5f, -1.7f, 90, .6f, at);
                    Bus(at, 1.5f, -1.7f, 90, EscortColor, 4).Go.transform.localScale = Vector3.one * .75f;
                    break;
                case Shape.Ring:
                    // O último trecho: as torres acendem em volta da região inteira.
                    b.Box(0, 0, 1.2f, 12.4f, 2.6f, 1, Concrete).Box(0, 2.6f, 1.2f, 12.6f, .3f, 1.3f, White);
                    Gateway(b, 0, .6f, 4, 4.4f);
                    for (int i = 0; i < 10; i++)
                    {
                        float x = i % 2 == 0 ? -Half : Half, z = South - 33 + i / 2 * 10.8f;
                        b.Box(x, 0, z, 1.4f, 3.4f, 1.4f, Concrete).Box(x, 3.4f, z, 1.7f, .3f, 1.7f, White).Ball(x, 4.1f, z, .7f, .8f, .7f, b.Lit ? LampColor(i) : Steel, .3f);
                        if (night && open) Glow(x, z, 7, new Color(1, .85f, .5f, .5f), at);
                    }
                    foreach (int s in new[] { -1, 1 }) b.Flag(s * 4.4f, 1, 5.4f, CrestColors[Style(Pick.Crest) - 1], White);
                    break;

                // ---------------- coração da cidade
                case Shape.Old:
                {
                    var built = new[] { progress.ProjectDone(Region.Projects[0]), progress.ProjectDone(Region.Projects[1]), progress.ProjectDone(Region.Projects[2]) };
                    Color old = Malha.Fixed(.62f, .58f, .52f);
                    b.Box(-1.9f, 0, .8f, 1.9f, 3.4f, 2.6f, built[0] ? Malha.Fixed(.72f, .22f, .26f) : old).Box(-1.9f, 3.4f, .8f, 2.1f, .5f, 2.8f, built[0] ? Gold : Stone).Door(-1.9f, -.55f, Dark, 1);
                    b.Box(0, 0, .8f, 1.8f, 2.6f, 2.6f, built[1] ? Malha.Fixed(.36f, .62f, .46f) : old).Door(0, -.55f, Wood, .8f);
                    b.Box(1.9f, 0, .8f, 1.9f, 3, 2.6f, built[2] ? Malha.Fixed(.96f, .76f, .34f) : old).Door(1.9f, -.55f, Blue, .8f).Box(1.9f, 3, .8f, 2.1f, .2f, 2.8f, built[2] ? Roof : Stone);
                    if (built[0]) b.Sign(-1.9f, 2.2f, -.6f, 1.5f, .8f, Gold, Red);
                    for (int i = 0; i < 5; i++) b.M.Box(b.O + new Vector3(-.72f + i * .36f, 2, -.95f), new Vector3(.36f, .08f, .9f), built[1] ? i % 2 == 0 ? Red : White : Stone, Quaternion.Euler(-22, 0, 0)); // o toldo do mercado
                    if (built[1]) b.Flowers(0, -1.7f, 1.4f, 4, Red, Orange);
                    if (built[2]) b.Ball(1.9f, 3.7f, .2f, .6f, .6f, .6f, Gold).Window(1.35f, 2, -.55f, .4f, .5f).Window(2.45f, 2, -.55f, .4f, .5f);
                    break;
                }
                case Shape.Library:
                    b.Box(0, 0, .6f, 5.2f, 3, 3, Cream).Ends(3, 5.2f, 3, 1.1f, Cream).Gable(3, 5.6f, 3.5f, 1.2f, Malha.Fixed(.30f, .46f, .42f)).Windows(4, .9f, -.95f, 1.35f, .8f, 1.4f).Door(0, -.95f, Wood, 1);
                    for (int i = 0; i < 9; i++) b.Box(-2.2f + i * .28f, 0, -2, .24f, .7f + i % 3 * .16f, .5f, new[] { Red, Blue, Yellow, Leaf, White }[i % 5]);
                    b.Sign(1.6f, .8f, -2, 1.5f, .9f, Leaf, White);
                    break;
                case Shape.Park:
                    Floor("leafy_grass", new Color(1.05f, 1.15f, .8f), .25f, 0, 0, 6, 5.4f, .045f, at);
                    foreach (var (x, z) in new[] { (-2.1f, 1.7f), (2.1f, 1.6f), (-2.2f, -1.2f) }) { b.Pole(x, z, .13f, 1.2f, Wood).Ball(x, 2, z, 1.7f, 1.6f, 1.6f, Leaf, .75f); }
                    b.Box(.6f, 0, .8f, 1.5f, .9f, 1.3f, Red).Box(.6f, 0, .1f, .6f, .6f, .06f, Dark); // a casinha
                    b.O += new Vector3(.6f, 0, .8f); b.Gable(.9f, 1.8f, 1.6f, .6f, Blue); b.O -= new Vector3(.6f, 0, .8f);
                    b.Ball(1.6f, .25f, -1.4f, .5f, .5f, .5f, Orange).Ball(-.6f, .14f, -1.6f, .8f, .2f, .22f, White, .1f);
                    break;
                case Shape.Railway:
                    Block(b, 0, .8f, 5, 2.6f, 1.8f, Brick, White, 1, 4);
                    b.Box(0, 2.6f, .8f, 1.5f, 1.9f, 1.6f, Brick).Ball(0, 3.8f, -.02f, 1, 1, .1f, White, .05f).Box(0, 3.8f, -.1f, .07f, .36f, .05f, Dark).Box(.12f, 3.76f, -.1f, .28f, .07f, .05f, Dark);
                    b.O += new Vector3(0, 0, .8f); b.Gable(4.5f, 1.9f, 2, .6f, Malha.Fixed(.30f, .42f, .50f)); b.O -= new Vector3(0, 0, .8f);
                    b.Door(0, -.15f, Wood, 1).Box(0, 0, -1, 5.8f, .35f, 1.2f, Concrete).Box(0, .36f, -1.5f, 5.8f, .03f, .14f, Yellow);
                    break;
                case Shape.Train:
                    foreach (int s in new[] { -1, 1 }) b.Box(-1, .06f, s * .5f, 15, .12f, .12f, Steel);
                    for (int i = 0; i < 19; i++) b.Box(-8.2f + i * .8f, 0, 0, .3f, .08f, 1.7f, Wood);
                    if (!open || progress.MissionWon(Special.Rail))
                        for (int i = 0; i < 4; i++)
                        {
                            float x = -3 + i * 2.5f;
                            var c = i == 0 ? Red : i % 2 == 0 ? Yellow : Blue;
                            b.Ball(x, 1.1f, 0, 2.3f, 1.7f, 1.5f, c, .2f).Box(x, 1.1f, -.77f, 1.8f, .5f, .05f, b.Lit ? b.Lamp * .85f : Glass).Ball(x - .7f, .32f, -.6f, .5f, .5f, .3f, Dark).Ball(x + .7f, .32f, -.6f, .5f, .5f, .3f, Dark);
                            if (i == 0) b.Ball(x - .6f, 2.3f, 0, .4f, .9f, .4f, Dark, .15f).Ball(x - 1.2f, .9f, 0, .3f, .5f, .5f, b.Lamp);
                        }
                    else b.Pole(-3.6f, -.9f, .07f, 2.4f, Iron).Ball(-3.6f, 2.5f, -.9f, .4f, .4f, .4f, Red);
                    break;
                case Shape.Museum:
                    b.Box(0, 0, 1, 5.4f, 3, 2.4f, Concrete).Box(0, .2f, -.22f, 5, 2.4f, .1f, Glass).Box(0, 3, 1, 5.8f, .25f, 2.9f, Dark).Sign(0, 3.2f, -.3f, 2.4f, .7f, Orange, White);
                    int cars = 0;
                    foreach (var p in Regions.All[2].Projects) if (progress.ProjectDone(p)) cars++;
                    for (int i = 0; i < 3; i++) b.Box(-1.8f + i * 1.8f, 0, -1.5f, 1.6f, .18f, 2, White);
                    Bus(at, -1.8f, -1.5f, 200, new Color(.95f, .46f, .1f), 4).Place(new Vector3(-1.8f, .18f, -1.5f), 200); // o que levou as primeiras 25 pessoas
                    if (cars > 0) { var v = Bus(at, 0, -1.5f, 180, new Color(1, .74f, .1f), 6); v.Place(new Vector3(0, .18f, -1.5f), 180); v.Go.transform.localScale = Vector3.one * .75f; }
                    if (cars > 2) Prop("Cenario/empilhadeira", 1.8f, -1.5f, 150, .75f, at);
                    break;
                case Shape.CityHall:
                    b.Box(0, 0, .6f, 5.4f, 3.2f, 3, White).Box(0, 3.2f, .6f, 5.7f, .25f, 3.3f, Concrete).Windows(4, 1.8f, -.95f, 1.35f).Box(0, 3.4f, .6f, 1.7f, 2, 1.7f, White).Ball(0, 5.6f, .6f, 1.7f, 1.5f, 1.7f, Malha.Fixed(.30f, .56f, .52f), .75f);
                    for (int i = 0; i < 4; i++) b.Ball(-1.5f + i, 1.3f, -1.5f, .3f, 2.6f, .3f, White, .14f);
                    b.Box(0, 2.6f, -1.3f, 3.8f, .3f, 1, White).Box(0, 0, -1.7f, 4, .2f, 1.2f, Concrete).Door(0, -.95f, Wood, 1);
                    Crest(b, 0, 4.4f, -.3f, 1.1f);
                    foreach (int s in new[] { -1, 1 }) b.Flag(s * 2.5f - .3f, -2, 4, CrestColors[Style(Pick.Crest) - 1], White);
                    break;
                case Shape.Square:
                    Floor("concrete_pavers", new Color(1.45f, 1.38f, 1.25f), .2f, 0, 0, 11, 6.4f, .045f, at);
                    for (int i = 0; i < 28; i++) { float a = i * Mathf.PI / 14; b.Box(Mathf.Cos(a) * 3.2f, 0, Mathf.Sin(a) * 2.2f, .68f, .14f, .26f, Stone, -a * Mathf.Rad2Deg + 90); }
                    foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) b.Box(x * 5, 0, z * 2.9f, .14f, 3.6f, .14f, Iron).Ball(x * 5, 3.7f, z * 2.9f, .4f, .4f, .4f, b.Lit ? b.Lamp : Steel);
                    if (Won < 1000) b.Box(0, 0, 0, 2.4f, .5f, 2.2f, Concrete).Box(0, .5f, 0, 1.8f, 1.6f, 1.6f, Malha.Fixed(.86f, .87f, .90f)); // o que vai ser inaugurado está coberto
                    break;
                case Shape.Monument:
                    if (open) Monument(b, at);
                    break;
            }
        }

        /// <summary>Uma buzina dourada em cima de um carro: foi assim que tudo começou.</summary>
        void Monument(Peca b, Transform at)
        {
            int look = Style(Pick.Finale);
            Color main = look == 2 ? Gold : look == 3 ? Stone : Malha.Fixed(1.1f, .55f, .16f);
            b.Box(0, 0, 0, 2.8f, .4f, 2.4f, Concrete).Box(0, .4f, 0, 2.2f, 1.1f, 1.9f, White).Box(0, .7f, -1, 1.6f, .5f, .08f, Gold);
            b.Ball(0, 2, 0, 1.9f, .7f, 1, main, .25f).Ball(0, 2.5f, 0, 1.1f, .6f, .85f, main * .92f, .2f).Ball(-.6f, 1.68f, -.45f, .42f, .42f, .2f, Dark).Ball(.6f, 1.68f, -.45f, .42f, .42f, .2f, Dark);
            for (int i = 0; i < 5; i++) b.Ball(0, 3.2f + i * .42f, 0, .26f + i * .2f, .5f, .26f + i * .2f, main, .1f);
            b.Ball(0, 5.5f, 0, 1.3f, .2f, 1.3f, Gold, .1f);
            if (look == 1) for (int i = 0; i < 26; i++) b.Box(Roll(-4.8f, 4.8f), .06f, Roll(-2.8f, 2.8f), .2f, .03f, .2f, new[] { Red, Blue, Yellow, Leaf, Bloom }[i % 5], Roll(0, 90));
            if (look == 2) b.Bulbs(-3.2f, -1.6f, 3.2f, -1.6f, 2.6f, 14, _ => Gold * 1.6f);
            if (night) Glow(0, 0, 11, new Color(1, .82f, .45f, .6f), at);
            // Os primeiros sacos de areia guardam a entrada até hoje.
            foreach (int s in new[] { -1, 1 }) Prop("Cenario/barreira", s * 3.6f, South - 24.6f - .9f, s * 12, .8f, at);
        }

        // ---------------------------------------------------------------- moradores com nome

        static readonly (string model, Color cloth, float tint)[] Cast =
        {
            ("Female_Adult_01", new Color(.92f, .42f, .46f), .75f), ("Female_Adult_09", new Color(.96f, .58f, .16f), .8f), ("Female_Adult_02", new Color(.30f, .40f, .30f), .85f),
            ("Female_Adult_05", new Color(.20f, .34f, .62f), .85f), ("Business_Male_01", new Color(.48f, .32f, .22f), .7f)
        };
        static readonly Mesh[] hats = new Mesh[5];

        /// <summary>O ponto de apoio fica no alto do cabelo; os chapéus encaixam um pouco abaixo dele.</summary>
        sealed class Hat
        {
            readonly Malha m = new Malha();
            public void Round(Vector3 at, Vector3 size, float r, Color c) => m.Round(new Vector3(at.x * .95f, at.y - .06f, at.z * .95f + .03f), new Vector3(size.x * .95f, size.y, size.z * .95f), r * .95f, c);
            public Mesh Build() => m.Build();
        }

        /// <summary>O chapéu de Inês, Jade, Íris, Dalva e Otto, para reconhecer cada um de longe.</summary>
        internal static Mesh CastHat(Voice v)
        {
            int i = (int)v - 6;
            if (hats[i] != null) return hats[i];
            var m = new Hat();
            switch (v)
            {
                case Voice.Ines: // lenço vermelho com bolinhas
                    m.Round(new Vector3(0, .105f, -.03f), new Vector3(.31f, .24f, .34f), .15f, Malha.Fixed(.86f, .20f, .22f));
                    m.Round(new Vector3(0, .0f, -.19f), new Vector3(.16f, .12f, .1f), .05f, Malha.Fixed(.70f, .14f, .17f));
                    for (int k = 0; k < 5; k++) m.Round(new Vector3(-.1f + k * .05f, .17f - Mathf.Abs(k - 2) * .03f, .12f), Vector3.one * .035f, .017f, White);
                    break;
                case Voice.Jade: // capacete laranja com óculos de solda
                    m.Round(new Vector3(0, .115f, -.01f), new Vector3(.32f, .25f, .35f), .16f, Malha.Fixed(1, .50f, .08f));
                    foreach (int s in new[] { -1, 1 }) m.Round(new Vector3(s * .07f, .11f, .155f), new Vector3(.12f, .11f, .06f), .05f, Dark);
                    break;
                case Voice.Iris: // boina verde e fone de rádio
                    m.Round(new Vector3(.03f, .10f, 0), new Vector3(.40f, .12f, .38f), .06f, Malha.Fixed(.26f, .42f, .24f));
                    m.Round(new Vector3(-.1f, .10f, .17f), Vector3.one * .07f, .03f, Gold);
                    foreach (int s in new[] { -1, 1 }) m.Round(new Vector3(s * .115f, -.02f, 0), new Vector3(.06f, .12f, .11f), .03f, Dark);
                    m.Round(new Vector3(.07f, -.09f, .12f), new Vector3(.03f, .03f, .12f), .015f, Dark);
                    break;
                case Voice.Dalva: // quepe de motorista
                    m.Round(new Vector3(0, .11f, 0), new Vector3(.38f, .10f, .38f), .05f, Malha.Fixed(.16f, .26f, .50f));
                    m.Round(new Vector3(0, .05f, 0), new Vector3(.29f, .10f, .30f), .05f, Malha.Fixed(.94f, .76f, .22f));
                    m.Round(new Vector3(0, .01f, .17f), new Vector3(.22f, .03f, .14f), .015f, Dark);
                    break;
                default: // chapéu-coco
                    m.Round(new Vector3(0, .02f, 0), new Vector3(.44f, .04f, .46f), .02f, Malha.Fixed(.28f, .19f, .13f));
                    m.Round(new Vector3(0, .11f, 0), new Vector3(.28f, .25f, .30f), .13f, Malha.Fixed(.34f, .23f, .16f));
                    m.Round(new Vector3(0, .05f, 0), new Vector3(.29f, .05f, .31f), .025f, Red);
                    break;
            }
            return hats[i] = m.Build();
        }

        internal static (string model, Color cloth, float tint) LookOf(Voice v) => Cast[(int)v - 6];

        Vizinho AddVoice(Voice v, Vector3 at)
        {
            var (model, cloth, tint) = (int)v < 5 ? Refugio.LookOf((int)v) : LookOf(v);
            var one = Add(model, at);
            one.Who.Wear(cloth, tint);
            one.Who.RestYaw = 180;
            one.Hat = Modelos.Object("chapeu", (int)v < 5 ? Refugio.Hat((int)v) : CastHat(v), Malha.Tint(Color.white), scene, false).transform;
            return one;
        }

        // ---------------------------------------------------------------- o encerramento

        readonly List<Veiculo> convoy = new List<Veiculo>();

        /// <summary>O último comboio entra pela primeira Barricada, atravessa a cidade acesa e para na grande praça.</summary>
        void PlayFinale(Mark mark)
        {
            EndFilm();
            // Quem mora aqui espera na praça, cada um com seu chapéu.
            foreach (var v in people) { v.Who.Go.SetActive(false); if (v.Hat != null) v.Hat.gameObject.SetActive(false); }
            people.Clear();
            film = new Filme { Mark = mark, Start = Now, Seconds = 24, Look = -30, Deep = 13 };
            Voice[] all = { Voice.Nando, Voice.Helena, Voice.Joao, Voice.Marcos, Voice.Sofia, Voice.Ines, Voice.Jade, Voice.Iris, Voice.Dalva, Voice.Otto };
            var c = Places[mark.No];
            for (int i = 0; i < all.Length; i++)
            {
                float a = Mathf.Lerp(200, 340, i / 9f) * Mathf.Deg2Rad;
                var v = AddVoice(all[i], new Vector3(Mathf.Cos(a) * 4.4f, 0, c.z + Mathf.Sin(a) * 1.5f - .6f));
                v.Still = true;
                film.Cast.Add(v);
            }
            if (dog == null && progress.Met(Resident.Max)) dog = new Cachorro(scene);
            dog?.Place(new Vector3(0, 0, c.z - 3.2f));
            var colors = new[] { new Color(.95f, .46f, .1f), new Color(.98f, .72f, .12f), new Color(.2f, .6f, .9f), new Color(.85f, .25f, .25f) };
            for (int i = 0; i < 4; i++)
            {
                var car = Bus(scene, 0, South - 8 - i * 6.4f, 0, colors[i], i == 0 ? 4 : i == 2 ? 6 : 10, i == 0 ? 4 : i == 2 ? 6 : 10);
                car.Go.transform.localScale = Vector3.one * .9f;
                convoy.Add(car);
            }
            Fit(view);
            Sound("motor");
        }

        void UpdateFinale(float now, float dt)
        {
            float t = now - film.Start, z = Places[film.Mark.No].z;
            float lead = Mathf.Lerp(South - 6, z - 6.4f, Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / 12)));
            for (int i = 0; i < convoy.Count; i++) convoy[i].Place(new Vector3(0, 0, lead - i * 6.4f), 0);
            // A câmera acompanha o comboio e depois abre para mostrar a praça.
            float open = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - 11) / 4));
            film.Look = Mathf.Lerp(Mathf.Max(lead - 1, South + 4) - z, -3, open);
            film.Deep = Mathf.Lerp(14, 18, open);
            Fit(view);
            if (film.Step == 0 && t > 3) { film.Step = 1; Sound("buzina"); }
            if (film.Step == 1 && t > 12.2f) { film.Step = 2; Sound("porta"); }
            if (film.Step == 2 && t > 14.5f)
            {
                film.Step = 3;
                Sound("vitoria");
                dog?.Cheer();
                Glow(0, z, 20, new Color(1, .82f, .5f, .5f));
                partyUntil = now + 12;
                for (int i = 0; i < 3; i++) effects.Burst(new Vector3(-3 + i * 3, 5, z), 30, i == 1 ? new Color(1, .8f, .2f) : new Color(1, .4f, .2f), 7);
            }
            if (t > film.Seconds) EndFilm();
        }
    }
}
