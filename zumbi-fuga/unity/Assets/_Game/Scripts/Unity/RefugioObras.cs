using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>O que as melhorias, as expedições e os episódios acrescentam à cidade.</summary>
    sealed partial class Refugio
    {
        Transform copter, rotor;
        Renderer beam, signal;

        static readonly Color Wood = Malha.Fixed(.46f, .31f, .19f), Iron = Malha.Fixed(.20f, .22f, .25f), Orange = Malha.Fixed(.95f, .45f, .08f), Lamp = Malha.Fixed(2.2f, 1.9f, 1.2f);

        void Growth()
        {
            copter = rotor = null;
            beam = signal = null;
            float w = Stages[stage].half;
            Decorate();
            if (city.Garden > 0) MoreGarden();
            if (city.Tower > 0) MoreTower();
            if (city.Workshop > 0) MoreWorkshop(new Vector3(-w + 1.8f, 0, 3.4f));
            if (city.Post) Prop("Cenario/caminhao", w - 1.7f, -4.6f, 0, .75f);
            if (city.Copter > 0) Helicopter();
            if (city.Camp) Camp();
            if (city.Found) Prop("Cenario/tenda", -7.3f, -4.4f, 165, .75f);
            if (city.Signal)
            {
                var m = new Malha();
                float top = Modelos.Load(Plan[10].Model).bounds.max.y * Plan[10].Size;
                m.Round(Plan[10].At + Vector3.up * (top + .1f), Vector3.one * .55f, .27f, Malha.Fixed(2.6f, .25f, .15f));
                Shape("luz", m);
                signal = Glow(Plan[10].At.x, Plan[10].At.z, 7, new Color(1, .15f, .1f, .5f));
            }
        }

        void MoreGarden()
        {
            var m = new Malha();
            // Nível 1: mais um canteiro, de abóboras.
            m.Box(new Vector3(5.5f, .1f, 2.95f), new Vector3(4.6f, .2f, .72f), Wood);
            m.Box(new Vector3(5.5f, .13f, 2.95f), new Vector3(4.44f, .2f, .56f), Malha.Fixed(.24f, .16f, .10f));
            for (int i = 0; i < 6; i++) m.Round(new Vector3(3.7f + i * .72f, .36f, 2.95f), new Vector3(.42f, .34f, .42f), .17f, Malha.Fixed(.98f, .48f, .06f));
            if (city.Garden > 1)
            {
                // Nível 2: espantalho e tambores de água.
                var at = new Vector3(8.4f, 0, 1.3f);
                m.Box(at + Vector3.up * .8f, new Vector3(.1f, 1.6f, .1f), Wood);
                m.Box(at + Vector3.up * 1.15f, new Vector3(1.3f, .1f, .1f), Wood);
                m.Round(at + Vector3.up * 1.05f, new Vector3(.62f, .7f, .32f), .15f, Malha.Fixed(.72f, .16f, .12f));
                m.Round(at + Vector3.up * 1.68f, Vector3.one * .42f, .2f, Malha.Fixed(.92f, .78f, .48f));
                m.Round(at + Vector3.up * 1.88f, new Vector3(.85f, .06f, .85f), .4f, Malha.Fixed(.80f, .60f, .25f));
                m.Round(at + Vector3.up * 1.98f, new Vector3(.4f, .26f, .4f), .13f, Malha.Fixed(.80f, .60f, .25f));
                for (int i = 0; i < 2; i++) m.Round(new Vector3(8.35f, .5f, -.3f - i * .8f), new Vector3(.66f, 1, .66f), .3f, Malha.Fixed(.10f, .38f, .72f));
            }
            Shape("horta2", m);
            if (city.Garden < 3) return;
            // Nível 3: pomar com frutas.
            foreach (var at in new[] { new Vector3(8.6f, 0, 3.4f), new Vector3(8.7f, 0, 5.6f), new Vector3(8.6f, 0, 7.8f) })
            {
                var tree = Prop("Cenario/bordo", at.x, at.z, at.z * 70, .42f);
                float high = tree.GetComponent<Renderer>().bounds.max.y;
                var fruit = new Malha();
                for (int i = 0; i < 10; i++)
                {
                    float a = i * 2.4f, r = .75f - i * .05f;
                    fruit.Round(at + new Vector3(Mathf.Cos(a) * r, high * (.6f + i * .035f), Mathf.Sin(a) * r), Vector3.one * .24f, .12f, Malha.Fixed(1.1f, .14f, .08f));
                }
                Shape("frutas", fruit);
            }
        }

        void MoreTower()
        {
            var at = Plan[5].At;
            var m = new Malha();
            float top = Modelos.Load(Plan[5].Model).bounds.max.y * Plan[5].Size;
            // Nível 1: bandeira no alto.
            m.Stake(at + new Vector3(0, top - .2f, 0), .06f, 1.8f, Iron);
            m.Box(at + new Vector3(.6f, top + 1.2f, 0), new Vector3(1.15f, .7f, .05f), Orange);
            if (city.Tower > 1)
            {
                // Nível 2: mural com o mapa.
                var b = at + new Vector3(-2.3f, 0, -2.3f);
                foreach (int s in new[] { -1, 1 }) m.Stake(b + new Vector3(s * .7f, 0, 0), .07f, 1.7f, Wood);
                m.Box(b + Vector3.up * 1.15f, new Vector3(1.7f, 1.05f, .09f), Wood);
                m.Box(b + new Vector3(0, 1.15f, -.06f), new Vector3(1.5f, .86f, .04f), Malha.Fixed(.93f, .87f, .70f));
                m.Box(b + new Vector3(-.2f, 1.2f, -.09f), new Vector3(.9f, .08f, .02f), Malha.Fixed(.25f, .50f, .75f), Quaternion.Euler(0, 0, 24));
                foreach (var p in new[] { new Vector2(-.5f, 1.35f), new Vector2(.1f, 1f), new Vector2(.5f, 1.4f) })
                    m.Round(b + new Vector3(p.x, p.y, -.1f), Vector3.one * .15f, .07f, Malha.Fixed(1.2f, .12f, .08f));
            }
            if (city.Tower > 2)
            {
                // Nível 3: holofote que varre o chão lá fora.
                m.Round(at + new Vector3(-1.1f, TowerFloor + 1.2f, -1.2f), Vector3.one * .6f, .28f, Lamp);
                beam = Glow(0, -10, 6.5f, new Color(1, .93f, .7f, night ? .6f : .28f));
            }
            Shape("torre2", m);
        }

        void MoreWorkshop(Vector3 at)
        {
            var m = new Malha();
            // Nível 1: telhado de duas águas, recuado para a câmera ver o que está embaixo.
            foreach (int x in new[] { -1, 1 })
                foreach (float z in new[] { .4f, 2.5f }) m.Stake(at + new Vector3(x * 1.45f, 0, z), .09f, 2.3f, Wood);
            var roof = city.Workshop > 1 ? Malha.Fixed(.90f, .38f, .07f) : Malha.Fixed(.45f, .48f, .50f);
            foreach (int x in new[] { -1, 1 })
                for (int i = 0; i < 4; i++)
                    m.Box(at + new Vector3(x * .8f, 2.6f, .55f + i * .6f), new Vector3(1.8f, .09f, .57f), roof * (i % 2 == 0 ? 1 : .82f), Quaternion.Euler(0, 0, x * -20));
            if (city.Workshop > 1)
            {
                // Nível 2: bancada com ferramentas e armário vermelho.
                m.Box(at + new Vector3(0, .8f, 2.3f), new Vector3(2.5f, .12f, .7f), Wood);
                foreach (int x in new[] { -1, 1 }) m.Box(at + new Vector3(x * 1.1f, .4f, 2.3f), new Vector3(.12f, .8f, .6f), Wood);
                m.Box(at + new Vector3(1.85f, .55f, -1.2f), new Vector3(.55f, 1.1f, .8f), Malha.Fixed(.80f, .10f, .08f));
                for (int i = 0; i < 3; i++) m.Box(at + new Vector3(1.57f, .3f + i * .3f, -1.2f), new Vector3(.03f, .05f, .5f), Iron);
            }
            if (city.Workshop > 2)
            {
                // Nível 3: letreiro com a chave de boca e lâmpadas em volta.
                var s = at + new Vector3(0, 3.35f, .4f);
                m.Box(s, new Vector3(2.5f, .95f, .1f), Malha.Fixed(.07f, .10f, .16f));
                m.Box(s + Vector3.back * .08f, new Vector3(1.2f, .17f, .05f), Lamp, Quaternion.Euler(0, 0, 20));
                foreach (int x in new[] { -1, 1 }) m.Round(s + new Vector3(x * .6f, x * .22f, -.08f), new Vector3(.38f, .38f, .08f), .17f, Lamp);
                for (int i = 0; i < 9; i++)
                    foreach (int y in new[] { -1, 1 }) m.Round(s + new Vector3(-1.2f + i * .3f, y * .45f, -.08f), Vector3.one * .13f, .06f, i % 2 == 0 ? Lamp : Malha.Fixed(2.2f, .7f, .15f));
                Glow(at.x, at.z, 5, new Color(1, .75f, .35f, night ? .45f : .15f));
            }
            Shape("oficina2", m);
        }

        /// <summary>As partes chegam em caixotes; com todas, o helicóptero voa em volta da cidade.</summary>
        void Helicopter()
        {
            if (city.Copter < Core.RefugeConfig.CopterParts)
            {
                for (int i = 0; i < city.Copter; i++)
                {
                    Prop("Cenario/palete", -9.5f, -6.1f + i * 1.8f, i * 12);
                    var box = new Malha();
                    var at = new Vector3(-9.5f, .55f, -6.1f + i * 1.8f);
                    box.Box(at, new Vector3(1.3f, .8f, 1), Malha.Fixed(.34f, .42f, .24f), Quaternion.Euler(0, i * 12, 0));
                    box.Box(at + Vector3.up * .41f, new Vector3(1.32f, .03f, .2f), Malha.Fixed(1f, .75f, .1f), Quaternion.Euler(0, i * 12, 0));
                    Shape("caixote", box);
                }
                return;
            }
            copter = Prop("Cenario/helicoptero", 0, 0, 0, .55f).transform;
            float top = Modelos.Load("Cenario/helicoptero").bounds.max.y;
            var blade = new Malha();
            foreach (int turn in new[] { 0, 90 }) blade.Box(Vector3.zero, new Vector3(7, .05f, .3f), Malha.Fixed(.10f, .11f, .12f), Quaternion.Euler(0, turn, 0));
            rotor = Shape("rotor", blade).transform;
            rotor.SetParent(copter, false);
            rotor.localPosition = new Vector3(0, top + .05f, 0);
        }

        void Camp()
        {
            Prop("Cenario/tenda", -5.4f, 23.6f, 190, .8f); // atrás dela a câmera não alcança
            Prop("Cenario/maca", -2.4f, 17.3f, 95);
            var m = new Malha();
            var at = new Vector3(-3.2f, 0, 13.2f);
            m.Stake(at, .07f, 1.7f, Iron);
            m.Box(at + Vector3.up * 1.6f, new Vector3(1.05f, .9f, .08f), Malha.Fixed(1.05f, 1.05f, 1.05f));
            m.Box(at + new Vector3(0, 1.6f, -.06f), new Vector3(.62f, .2f, .04f), Malha.Fixed(.05f, .60f, .28f));
            m.Box(at + new Vector3(0, 1.6f, -.06f), new Vector3(.2f, .62f, .04f), Malha.Fixed(.05f, .60f, .28f));
            Shape("placa", m);
        }

        /// <summary>A família que o Max encontrou.</summary>
        void AddFound()
        {
            if (!city.Found) return;
            Add("Female_Adult_01", 5, new Vector3(-6.4f, 0, -2.6f));
            Add("Male_Adult_02", 5, new Vector3(-7.6f, 0, -2.4f));
            Add("Female_Adult_05", 3, new Vector3(-6.2f, 0, -5.9f), true).Base = DecorOf(Core.Slot.Dog) > 0 ? new Vector3(-8.6f, 0, -5.9f) : new Vector3(-6.4f, 0, -5.8f);
        }

        void LiveGrowth(float now)
        {
            if (copter != null)
            {
                float a = now * .32f, middle = Mathf.Min(12, far / 2);
                var at = new Vector3(Mathf.Cos(a) * half * .72f, 8 + Mathf.Sin(now * .9f) * .35f, middle + Mathf.Sin(a) * (far * .36f));
                var way = new Vector3(-Mathf.Sin(a) * half * .72f, 0, Mathf.Cos(a) * far * .36f);
                copter.localPosition = at;
                copter.localRotation = Quaternion.LookRotation(way) * Quaternion.Euler(8, 0, 0);
                rotor.localRotation = Quaternion.Euler(0, now * 900, 0);
            }
            if (beam != null) beam.transform.localPosition = new Vector3(Mathf.Sin(now * .4f) * 8, .07f, -10 + Mathf.Cos(now * .8f) * .6f);
            if (signal != null) signal.enabled = now % 1.6f < .8f;
        }

        /// <summary>Uma obra acabou de ficar pronta.</summary>
        public void Celebrate(int building)
        {
            effects.Burst(Plan[building].At + Vector3.up * 2.5f, 60, new Color(1, .75f, .25f), 7);
            touchedAt[building] = Now;
        }
    }
}
