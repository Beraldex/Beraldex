using System;
using System.Collections.Generic;
using FugaLotada.Core;
using UnityEngine;

namespace FugaLotada.Game
{
    enum Clima { Dia, Tarde, Nublado, Chuva, Noite }

    /// <summary>Um lugar da campanha: pisos, cores e objetos de rua.</summary>
    sealed class Tema
    {
        public Piso Patio, Rua, Lado, Calcada;
        public Color Vaga = new Color(.12f, .42f, .30f, .55f), Faixa = new Color(.98f, .75f, .15f, .85f);
        /// <summary>Repetido na beira da rua.</summary>
        public string Beira = "barreira";
        public float Passo = 2.6f;
        /// <summary>Objetos grandes nas laterais, ao lado das vagas e ao fundo; e miúdos perto das vagas.</summary>
        public string[] Grandes = { }, Fundo = { "barreira" }, Miudos = { };
        public string Destaque;
        public bool Neve;
    }

    readonly struct Piso
    {
        public readonly string Textura;
        public readonly Color Tom;
        public readonly float Escala;
        public Piso(string textura, float r, float g, float b, float escala = .18f)
        {
            Textura = textura;
            Tom = new Color(r, g, b);
            Escala = escala;
        }
    }

    sealed partial class Cenario
    {
        const string Asfalto = "asphalt_02", Cimento = "concrete_pavement", Bloco = "concrete_pavers", Grama = "leafy_grass",
            Folhas = "forest_leaves_03", Areia = "coast_sand_01", Deserto = "gravelly_sand", Neve = "snow_02",
            Gelo = "asphalt_snow", Pedra = "cobblestone_floor_04", Mato = "grass_path_2", Liso = "concrete_floor_worn_001", Terra = "brown_mud_dry";

        // Mesma ordem dos textos th0, th1...
        static readonly Tema[] Temas =
        {
            new Tema // supermercado
            {
                Patio = new Piso(Asfalto, 1.02f, 1f, .97f, .2f), Rua = new Piso(Asfalto, .62f, .62f, .64f, .16f), Lado = new Piso(Grama, .85f, .9f, .75f, .2f), Calcada = new Piso(Cimento, .95f, .94f, .92f, .22f),
                Beira = "carrinho", Passo = 4.3f, Grandes = new[] { "bordo" }, Destaque = "carro_coberto", Miudos = new[] { "maquina", "carrinho", "carrinho" }, Fundo = new[] { "carrinho", "cone", "carrinho" }
            },
            new Tema // hospital
            {
                Patio = new Piso(Liso, 1.75f, 1.8f, 1.85f), Rua = new Piso(Asfalto, .55f, .57f, .6f, .16f), Lado = new Piso(Bloco, 1.15f, 1.2f, 1.2f, .2f), Calcada = new Piso(Cimento, 1.05f, 1.06f, 1.08f, .22f),
                Vaga = new Color(.72f, .12f, .12f, .5f), Faixa = new Color(.95f, .95f, .95f, .8f),
                Beira = "banco_praca", Passo = 5.2f, Grandes = new[] { "ambulancia", "bordo" }, Destaque = "ambulancia", Miudos = new[] { "maca", "lixeira", "maca" }, Fundo = new[] { "maca", "cone", "maca" }
            },
            new Tema // posto de combustível
            {
                Patio = new Piso(Liso, 1.5f, 1.45f, 1.35f), Rua = new Piso(Asfalto, .5f, .5f, .52f, .16f), Lado = new Piso(Mato, .8f, .78f, .7f, .2f), Calcada = new Piso(Bloco, 1.1f, 1.08f, 1.05f, .2f),
                Vaga = new Color(.85f, .45f, .08f, .5f),
                Beira = "barril", Passo = 3.4f, Grandes = new[] { "cacamba", "bomba" }, Destaque = "bomba", Miudos = new[] { "maquina", "barril", "barril" }, Fundo = new[] { "barril", "bomba", "cone" }
            },
            new Tema // centro da cidade
            {
                Patio = new Piso(Bloco, 1.25f, 1.2f, 1.15f, .16f), Rua = new Piso(Asfalto, .55f, .55f, .58f, .16f), Lado = new Piso(Cimento, .74f, .75f, .76f, .22f), Calcada = new Piso(Cimento, .95f, .94f, .92f, .22f),
                Vaga = new Color(.10f, .32f, .62f, .55f),
                Beira = "banco_praca", Passo = 5f, Grandes = new[] { "ponto", "cacamba" }, Destaque = "cacamba", Miudos = new[] { "lixeira", "hidrante", "lixeira" }, Fundo = new[] { "carro_coberto", "barreira", "lixeira" }
            },
            new Tema // base militar
            {
                Patio = new Piso(Liso, 1.25f, 1.3f, 1.05f), Rua = new Piso(Terra, .75f, .74f, .66f, .14f), Lado = new Piso(Grama, .62f, .66f, .5f, .2f), Calcada = new Piso(Cimento, .78f, .8f, .7f, .22f),
                Vaga = new Color(.22f, .30f, .14f, .6f), Faixa = new Color(.92f, .92f, .85f, .55f),
                Beira = "sacos", Passo = 3.2f, Grandes = new[] { "caminhao", "tenda" }, Destaque = "caminhao", Miudos = new[] { "barril", "barril", "pneu" }, Fundo = new[] { "sacos", "sacos", "sacos" }
            },
            new Tema // aeroporto
            {
                Patio = new Piso(Liso, 1.9f, 1.9f, 1.9f), Rua = new Piso(Asfalto, .68f, .7f, .74f, .14f), Lado = new Piso(Grama, .95f, 1f, .8f, .2f), Calcada = new Piso(Bloco, 1.3f, 1.3f, 1.35f, .2f),
                Vaga = new Color(.16f, .20f, .28f, .6f),
                Beira = "cone", Passo = 2.4f, Grandes = new[] { "aviao" }, Destaque = "helicoptero", Miudos = new[] { "bagagem", "bagagem", "cone" }, Fundo = new[] { "bagagem", "cone", "bagagem" }
            },
            new Tema // porto
            {
                Patio = new Piso(Liso, 1.3f, 1.35f, 1.4f), Rua = new Piso(Asfalto, .5f, .53f, .57f, .16f), Lado = new Piso(Liso, .95f, 1f, 1.05f), Calcada = new Piso(Cimento, .75f, .78f, .82f, .22f),
                Vaga = new Color(.75f, .55f, .08f, .5f),
                Beira = "palete", Passo = 2.9f, Grandes = new[] { "conteiner", "conteiner", "empilhadeira" }, Destaque = "empilhadeira", Miudos = new[] { "palete", "barril", "barril" }, Fundo = new[] { "palete", "barril", "palete" }
            },
            new Tema // cidade tomada
            {
                Patio = new Piso(Asfalto, .82f, .78f, .74f, .2f), Rua = new Piso(Asfalto, .5f, .47f, .45f, .16f), Lado = new Piso(Terra, .62f, .58f, .55f), Calcada = new Piso(Cimento, .68f, .64f, .6f, .22f),
                Vaga = new Color(.45f, .10f, .08f, .5f), Faixa = new Color(.8f, .65f, .2f, .5f),
                Beira = "barreira", Grandes = new[] { "viatura", "arvore_seca", "cacamba" }, Destaque = "viatura", Miudos = new[] { "lixeira", "pneu", "pneu" }, Fundo = new[] { "barreira", "pneu", "barreira" }
            },
            new Tema // estrada de evacuação
            {
                Patio = new Piso(Asfalto, .95f, .93f, .9f, .2f), Rua = new Piso(Asfalto, .6f, .6f, .6f, .16f), Lado = new Piso(Folhas, 1.3f, 1.2f, 1f, .22f), Calcada = new Piso(Mato, .95f, .9f, .82f, .2f),
                Vaga = new Color(.80f, .38f, .06f, .5f),
                Beira = "barreira", Grandes = new[] { "bordo", "carro_coberto" }, Destaque = "caminhao", Miudos = new[] { "cone", "cone", "pneu" }, Fundo = new[] { "barreira", "cone", "barreira" }
            },
            new Tema // zona de resgate
            {
                Patio = new Piso(Bloco, 1.35f, 1.35f, 1.3f, .16f), Rua = new Piso(Asfalto, .6f, .62f, .64f, .16f), Lado = new Piso(Mato, .95f, .95f, .85f, .2f), Calcada = new Piso(Liso, 1.7f, 1.7f, 1.65f),
                Vaga = new Color(.10f, .42f, .55f, .55f),
                Beira = "sacos", Passo = 3.2f, Grandes = new[] { "helicoptero", "tenda" }, Destaque = "tenda", Miudos = new[] { "maca", "barril", "barril" }, Fundo = new[] { "sacos", "cone", "sacos" }
            },
            new Tema // deserto
            {
                Patio = new Piso(Deserto, .95f, .88f, .78f, .16f), Rua = new Piso(Asfalto, .78f, .70f, .58f, .16f), Lado = new Piso(Deserto, 1.2f, 1.1f, .95f), Calcada = new Piso(Terra, 1.3f, 1.2f, 1.05f),
                Vaga = new Color(.55f, .22f, .08f, .5f),
                Beira = "cacto2", Passo = 4.4f, Grandes = new[] { "cacto", "pedra" }, Destaque = "pedra", Miudos = new[] { "barril", "pneu", "cacto2" }, Fundo = new[] { "cacto2", "pedra", "cacto2" }
            },
            new Tema // praia
            {
                Patio = new Piso(Bloco, 1.55f, 1.45f, 1.3f, .16f), Rua = new Piso(Asfalto, .75f, .74f, .72f, .16f), Lado = new Piso(Areia, 1.75f, 1.6f, 1.3f), Calcada = new Piso(Areia, 1.6f, 1.5f, 1.25f),
                Vaga = new Color(.06f, .48f, .60f, .55f),
                Beira = "banco_praca", Passo = 5f, Grandes = new[] { "coqueiro", "guardasol", "salvavidas" }, Destaque = "guardasol", Miudos = new[] { "lixeira", "maquina", "lixeira" }, Fundo = new[] { "guardasol", "banco_praca", "guardasol" }
            },
            new Tema // montanha nevada
            {
                Patio = new Piso(Gelo, 1.15f, 1.2f, 1.28f, .16f), Rua = new Piso(Gelo, .72f, .76f, .84f, .16f), Lado = new Piso(Neve, 1.25f, 1.28f, 1.35f, .1f), Calcada = new Piso(Neve, 1.05f, 1.08f, 1.15f, .1f),
                Vaga = new Color(.12f, .28f, .50f, .5f), Neve = true,
                Beira = "barreira", Passo = 5.2f, Grandes = new[] { "pinheiro_neve" }, Destaque = "limpaneve", Miudos = new[] { "cone", "cone", "barril" }, Fundo = new[] { "barreira", "cone", "barreira" }
            },
            new Tema // cemitério
            {
                Patio = new Piso(Pedra, .85f, .85f, .86f, .16f), Rua = new Piso(Terra, .62f, .58f, .54f), Lado = new Piso(Grama, .55f, .6f, .5f, .2f), Calcada = new Piso(Pedra, .72f, .72f, .74f, .2f),
                Vaga = new Color(.25f, .16f, .36f, .55f), Faixa = new Color(.8f, .8f, .75f, .35f),
                Beira = "lapide", Passo = 2.7f, Grandes = new[] { "cruz", "arvore_seca", "lapide" }, Destaque = "cripta", Miudos = new[] { "cruz", "lapide", "lixeira" }, Fundo = new[] { "lapide", "cruz", "lapide" }
            },
            new Tema // floresta
            {
                Patio = new Piso(Mato, 1f, .95f, .85f, .16f), Rua = new Piso(Terra, .85f, .8f, .72f), Lado = new Piso(Folhas, 1.25f, 1.25f, 1f, .22f), Calcada = new Piso(Mato, .8f, .8f, .68f, .2f),
                Vaga = new Color(.30f, .20f, .10f, .55f), Faixa = new Color(.95f, .92f, .8f, .4f),
                Beira = "pinheiro", Passo = 6.5f, Grandes = new[] { "pinheiro", "pinheiro", "bordo" }, Destaque = "tenda", Miudos = new[] { "barril", "lixeira", "banco_praca" }, Fundo = new[] { "pinheiro", "banco_praca", "pinheiro" }
            }
        };

        GameObject sky, closedSlot, gate, barricade;
        float gateOpened = -1, barricadeAt;

        Tema Theme => Temas[LevelGenerator.Theme(game.Level.Number)];

        /// <summary>O clima varia dentro do mesmo cenário e entre uma volta e outra da campanha.</summary>
        Clima Weather
        {
            get
            {
                var level = game.Level;
                if (level.ThunderEvery > 0) return Clima.Chuva;
                if (level.HiddenQueue) return Clima.Noite;
                return (Clima)(((level.Number - 1) / 5 + (level.Number - 1) / 150) % 3);
            }
        }

        void Light()
        {
            var weather = Weather;
            bool deep = game.Level.VisibleQueue < 5;
            Color light = new Color(1, .93f, .80f), above = new Color(.50f, .55f, .62f), around = new Color(.40f, .39f, .38f);
            float power = 1.25f, yaw = -38, pitch = 52;
            switch (weather)
            {
                case Clima.Tarde:
                    light = new Color(1, .68f, .42f); power = 1.3f; yaw = -62; pitch = 34;
                    above = new Color(.50f, .46f, .55f); around = new Color(.48f, .38f, .34f);
                    break;
                case Clima.Nublado:
                    light = new Color(.86f, .91f, 1); power = .85f; pitch = 64;
                    above = new Color(.60f, .64f, .70f); around = new Color(.46f, .47f, .49f);
                    break;
                case Clima.Chuva:
                    light = new Color(.68f, .78f, .95f); power = .75f; pitch = 64;
                    above = new Color(.46f, .52f, .62f); around = new Color(.36f, .40f, .47f);
                    break;
                case Clima.Noite:
                    light = new Color(.66f, .75f, 1); power = deep ? .85f : 1.05f;
                    above = deep ? new Color(.32f, .37f, .50f) : new Color(.38f, .43f, .55f); around = new Color(.28f, .31f, .40f);
                    break;
            }
            sunColor = light;
            sunPower = power;
            sun.transform.rotation = Quaternion.Euler(pitch, yaw, 0);
            ambient = above;
            RenderSettings.ambientEquatorColor = around;
            RenderSettings.ambientGroundColor = new Color(.16f, .15f, .14f);
            camera.backgroundColor = Color.Lerp(new Color(.05f, .06f, .09f), above, weather == Clima.Noite ? 0 : .2f);
            ApplyLight(0, 0);

            if (sky != null) UnityEngine.Object.Destroy(sky);
            sky = null;
            if (weather == Clima.Chuva && !Theme.Neve) Falling("chuva", Texture2D.whiteTexture, new Color(.75f, .85f, 1, .28f), 420, 2.6f, .035f, .95f, 0);
            else if (Theme.Neve) Falling("neve", Modelos.Ui("disco"), new Color(1, 1, 1, .8f), 320, weather == Clima.Chuva ? .55f : .22f, .16f, .16f, .9f);
        }

        Color sunColor, ambient;
        float sunPower;

        /// <summary>red: sirene de perigo, de 0 a 1. flash: clarão de raio ou sinalizador.</summary>
        void ApplyLight(float red, float flash)
        {
            sun.color = Color.Lerp(sunColor, new Color(1, .30f, .22f), red * .75f);
            sun.intensity = sunPower * (1 + flash * 1.6f);
            RenderSettings.ambientSkyColor = Color.Lerp(ambient, new Color(.55f, .22f, .22f), red * .55f) * (1 + flash);
        }

        void Falling(string name, Texture2D texture, Color color, int count, float speed, float width, float length, float sway)
        {
            var rng = new System.Random(5);
            var v = new Vector3[count * 4];
            var uv = new Vector2[count * 4];
            var t = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                var p = new Vector3((float)rng.NextDouble(), (float)rng.NextDouble(), (float)rng.NextDouble());
                for (int k = 0; k < 4; k++) { v[i * 4 + k] = p; uv[i * 4 + k] = new Vector2(k / 2, k % 3 == 0 ? 0 : 1); }
                int a = i * 4, j = i * 6;
                t[j] = a; t[j + 1] = a + 1; t[j + 2] = a + 2; t[j + 3] = a; t[j + 4] = a + 2; t[j + 5] = a + 3;
            }
            var mesh = new Mesh { vertices = v, uv = uv, triangles = t, bounds = new Bounds(Vector3.zero, Vector3.one * 400) };
            var m = Modelos.Material("Chuva", texture, color);
            m.SetFloat("_Vel", speed); m.SetFloat("_Larg", width); m.SetFloat("_Comp", length); m.SetFloat("_Vento", sway);
            float top = 24, bottom = Bottom - 8;
            m.SetVector("_Centro", new Vector4(0, 0, (top + bottom) / 2, 0));
            m.SetVector("_Caixa", new Vector4(SideRoad * 2 + 12, 14, top - bottom, 0));
            sky = Modelos.Object(name, mesh, m, root, false);
        }

        void BuildGround()
        {
            slotsDrawn = game.SlotCount;
            if (ground != null) UnityEngine.Object.Destroy(ground.gameObject);
            ground = new GameObject("Chao").transform;
            ground.SetParent(root, false);
            var theme = Theme;
            float w = HalfWidth, b = Bottom, r = SideRoad + 2.6f;

            Plane(theme.Rua, 0, 0, 90, 130, 0);
            // Pátio com vagas pintadas.
            Plane(theme.Patio, 0, b / 2, w * 2, -b, .012f);
            var line = new Color(.92f, .92f, .88f, .30f);
            for (int i = 1; i < game.Level.Width; i++) Line(-w + i * C, b / 2, .07f, -b - .5f, line);
            for (int i = 2; i < game.Level.Height; i += 2) Line(0, -i * C, w * 2 - .4f, .07f, line);
            var edge = new Color(.95f, .95f, .9f, .8f);
            Line(0, 0, w * 2, .13f, edge); Line(0, b, w * 2, .13f, edge);
            Line(-w, b / 2, .13f, -b, edge); Line(w, b / 2, .13f, -b, edge);

            // Ruas em volta, com faixa tracejada.
            var dash = theme.Faixa;
            for (float x = -30; x <= 30; x += 2.4f) Line(x, RoadZ, 1.2f, .12f, dash);
            for (float x = -SideRoad; x <= SideRoad; x += 2.4f) Line(x, b - 2, 1.2f, .12f, dash);
            for (float z = b - .5f; z < 0; z += 2.4f) { Line(-SideRoad, z, .12f, 1.2f, dash); Line(SideRoad, z, .12f, 1.2f, dash); }

            // Vagas de embarque.
            for (int i = 0; i < game.SlotCount; i++) Line(BayX(i), BayZ, BayStep - .1f, 6.5f, theme.Vaga);
            for (int i = 0; i <= game.SlotCount; i++)
                Line(BayX(i) - BayStep / 2, BayZ, .14f, 6.7f, new Color(1, 1, 1, .9f));

            // Calçada da fila e terrenos em volta.
            Block(theme.Calcada, 0, QueueZ + .05f, 90, 3.1f, .14f);
            float side = 24;
            Block(theme.Lado, -r - side / 2, (b - 4) / 2 - .1f, side, -b + 4.2f, .14f);
            Block(theme.Lado, r + side / 2, (b - 4) / 2 - .1f, side, -b + 4.2f, .14f);
            Block(theme.Lado, 0, b - 4 - 10, 90, 20, .14f);
            for (float x = -30; x <= 30; x += 3.2f) Line(x, 18.2f, 1.7f, .13f, new Color(1, 1, 1, .45f));

            // Objetos de rua: a mesma fase sempre sai igual.
            var rng = new System.Random(game.Level.Number * 13);
            float Turn(float range) => (float)(rng.NextDouble() - .5) * range;
            bool wall = theme.Beira == "barreira" || theme.Beira == "sacos" || theme.Beira == "banco_praca";
            for (float z = b + 1; z < -1.5f; z += theme.Passo)
            {
                Prop(theme.Beira, -r - .75f, z, wall ? 90 : Turn(120)); Prop(theme.Beira, r + .75f, z + (wall ? 0 : 1), wall ? -90 : Turn(120));
            }
            int big = game.Level.Number;
            if (theme.Grandes.Length > 0)
                for (float z = b + 2.5f; z < 0; z += 7.5f)
                {
                    Big(theme.Grandes[big++ % theme.Grandes.Length], -1, r, z, Turn(24));
                    Big(theme.Grandes[big++ % theme.Grandes.Length], 1, r, z + 2, Turn(24));
                }
            for (float x = -r + 1; x < r; x += theme.Passo) Prop(theme.Beira, x, b - 4.9f, wall ? 0 : Turn(120));

            float bays = -BayX(0) + BayStep / 2;
            if (theme.Destaque != null)
            {
                float size = Half(theme.Destaque);
                Prop(theme.Destaque, -bays - size - .7f, BayZ, 6 + Turn(10));
            }
            for (int i = 0; i < theme.Miudos.Length; i++)
                Prop(theme.Miudos[i], bays + 1.1f + i % 2 * .9f, 9.5f - i * 1.7f, Turn(140));
            float[] far = { -4.6f, 4.3f, 7.4f };
            for (int i = 0; i < theme.Fundo.Length; i++) Prop(theme.Fundo[i], far[i % 3], 21.6f, Turn(40));

            BuildGate();
            BuildClosedSlot();
        }

        /// <summary>Metade da largura do objeto virado para a frente.</summary>
        static float Half(string name) => Modelos.Load("Cenario/" + name).bounds.extents.x;

        void Big(string name, int side, float r, float z, float turn)
        {
            var size = Modelos.Load("Cenario/" + name).bounds.extents;
            Prop(name, side * (r + 1.7f + Mathf.Max(size.x, Mathf.Min(size.z, 2.2f))), z, turn);
        }

        void Plane(Piso p, float x, float z, float w, float h, float y)
        {
            var go = Modelos.Object("piso", Modelos.Quad, Floor(p), ground, false);
            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localScale = new Vector3(w, 1, h);
        }

        void Block(Piso p, float x, float z, float w, float h, float height)
        {
            var go = Modelos.Object("calcada", Modelos.Box, Floor(p), ground);
            go.transform.localPosition = new Vector3(x, 0, z);
            go.transform.localScale = new Vector3(w, height, h);
        }

        Material Floor(Piso p)
        {
            float wet = Weather == Clima.Chuva ? .8f : 1;
            var m = Modelos.Material("Chao", Modelos.Texture("M/Cenario/" + p.Textura + "_Diffuse"), new Color(p.Tom.r * wet, p.Tom.g * wet, p.Tom.b * wet));
            m.SetFloat("_Escala", p.Escala);
            return m;
        }

        void Line(float x, float z, float w, float h, Color c)
        {
            var go = Modelos.Object("faixa", Modelos.Quad, Modelos.Paint(c), ground, false);
            go.transform.localPosition = new Vector3(x, .03f, z);
            go.transform.localScale = new Vector3(w, 1, h);
        }

        GameObject Prop(string name, float x, float z, float yaw, Transform parent = null)
        {
            var go = Modelos.Object(name, Modelos.Load("Cenario/" + name), Modelos.Skin("Cenario/" + name), parent ?? ground);
            go.transform.localPosition = new Vector3(x, 0, z);
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            return go;
        }

        // ---------------------------------------------------------------- portão, vaga interditada e barricada

        Vector3 GateCenter
        {
            get
            {
                float mid = Bottom / 2;
                switch (game.Level.GateSide)
                {
                    case Direction.Up: return new Vector3(0, 0, .45f);
                    case Direction.Right: return new Vector3(HalfWidth + .45f, 0, mid);
                    case Direction.Down: return new Vector3(0, 0, Bottom - .45f);
                    default: return new Vector3(-HalfWidth - .45f, 0, mid);
                }
            }
        }

        /// <summary>Onde escrever quantos carros faltam, enquanto o portão e a interdição existirem.</summary>
        public Vector3? GateMark => game.CarsLeft < game.Level.GateUntil ? GateCenter + Vector3.up : (Vector3?)null;
        public Vector3? ClosedMark => game.SlotClosed ? new Vector3(BayX(game.Level.Slots - 1), 1, BayZ) : (Vector3?)null;

        void BuildGate()
        {
            if (gate != null) UnityEngine.Object.Destroy(gate);
            gate = null;
            gateOpened = -1;
            if (game.CarsLeft >= game.Level.GateUntil) return;
            gate = new GameObject("portao");
            gate.transform.SetParent(root, false);
            gate.transform.localPosition = GateCenter;
            bool vertical = game.Level.GateSide == Direction.Left || game.Level.GateSide == Direction.Right;
            gate.transform.localRotation = Quaternion.Euler(0, vertical ? 90 : 0, 0);
            float length = vertical ? -Bottom : HalfWidth * 2;
            int parts = Mathf.RoundToInt(length / 1.1f);
            for (int i = 0; i < parts; i++)
            {
                float x = (i + .5f) / parts * length - length / 2;
                Piece(x, .62f, length / parts, .42f, .16f, i % 2 == 0 ? new Color(.86f, .10f, .08f) : new Color(.95f, .95f, .93f));
                if (i % 2 == 0) Piece(x, 0, .13f, 1.15f, .13f, new Color(.32f, .34f, .37f));
            }
        }

        void Piece(float x, float y, float w, float h, float d, Color c)
        {
            var go = Modelos.Object("parte", Modelos.Box, Modelos.Material("Objeto", Texture2D.whiteTexture, c), gate.transform);
            go.transform.localPosition = new Vector3(x, y, 0);
            go.transform.localScale = new Vector3(w, h, d);
        }

        void BuildClosedSlot()
        {
            if (closedSlot != null) UnityEngine.Object.Destroy(closedSlot);
            closedSlot = null;
            if (!game.SlotClosed) return;
            closedSlot = new GameObject("interditada");
            closedSlot.transform.SetParent(root, false);
            float x = BayX(game.Level.Slots - 1), h = BayStep / 2 - .45f;
            var t = closedSlot.transform;
            Prop("barreira", x, BayZ - 2.4f, 4, t); Prop("barreira", x, BayZ + 1.9f, -5, t);
            foreach (var (dx, dz) in new[] { (-h, -1.2f), (h, -1f), (-h, .7f), (h, .9f) }) Prop("cone", x + dx, BayZ + dz, dx * 40, t);
        }

        void UpdateObstacles(float now)
        {
            if (gate != null && game.CarsLeft >= game.Level.GateUntil)
            {
                if (gateOpened < 0) { gateOpened = now; Sound("portao"); }
                float t = (now - gateOpened) / .5f;
                gate.transform.localScale = new Vector3(1, Mathf.Max(.01f, 1 - t), 1);
                if (t >= 1) { UnityEngine.Object.Destroy(gate); gate = null; }
            }
            if (closedSlot != null && !game.SlotClosed)
            {
                UnityEngine.Object.Destroy(closedSlot);
                closedSlot = null;
                Sound("portao");
            }
            if (game.Shield > 0 && barricade == null)
            {
                barricade = new GameObject("barricada");
                barricade.transform.SetParent(root, false);
                for (int i = 0; i < 7; i++) Prop("sacos", (i - 3) * 2.75f, QueueZ + 2.35f + i % 2 * .18f, i % 2 * 180, barricade.transform);
                barricadeAt = now;
            }
            if (barricade == null) return;
            // Some quando segura o último barulho; treme enquanto os zumbis empurram.
            if (game.Shield == 0) { UnityEngine.Object.Destroy(barricade); barricade = null; return; }
            float up = Mathf.Clamp01((now - barricadeAt) / .35f);
            barricade.transform.localScale = new Vector3(1, up * (game.Shield > 1 ? 1.15f : .8f), 1);
            barricade.transform.localPosition = now < pushUntil ? new Vector3(Mathf.Sin(now * 60) * .06f, 0, -.05f) : Vector3.zero;
        }
    }
}
