using System.Collections.Generic;
using FugaLotada.Core;
using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>Caminho com curvas arredondadas, percorrido em um tempo fixo.</summary>
    sealed class Rota
    {
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<float> lengths = new List<float> { 0 };
        public float Length => lengths[lengths.Count - 1];

        public Rota(IList<Vector3> corners, float radius)
        {
            Add(corners[0]);
            for (int i = 1; i < corners.Count - 1; i++)
            {
                Vector3 p = corners[i], a = corners[i - 1] - p, b = corners[i + 1] - p;
                float r = Mathf.Min(radius, a.magnitude / 2, b.magnitude / 2);
                Vector3 from = p + a.normalized * r, to = p + b.normalized * r;
                for (int k = 0; k <= 8; k++)
                {
                    float t = k / 8f;
                    Add(Vector3.Lerp(Vector3.Lerp(from, p, t), Vector3.Lerp(p, to, t), t));
                }
            }
            Add(corners[corners.Count - 1]);
        }

        public Vector3 StartDirection => (points[1] - points[0]).normalized;

        void Add(Vector3 p)
        {
            if (points.Count > 0)
            {
                float d = Vector3.Distance(points[points.Count - 1], p);
                if (d < .001f) return;
                lengths.Add(Length + d);
            }
            points.Add(p);
        }

        Vector3 At(float distance)
        {
            if (distance <= 0) return points[0] + StartDirection * distance;
            int n = points.Count;
            if (distance >= Length) return points[n - 1] + (points[n - 1] - points[n - 2]).normalized * (distance - Length);
            return At(distance, out _);
        }

        /// <summary>Um veículo no caminho: a ponta da frente e a de trás seguem a mesma linha, então ele não corta a curva.</summary>
        public Vector3 Along(float distance, float reach, out float yaw)
        {
            Vector3 front = At(distance + reach), back = At(distance - reach), d = front - back;
            yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            return (front + back) / 2;
        }

        public Vector3 At(float distance, out float yaw)
        {
            int i = 1;
            while (i < points.Count - 1 && lengths[i] < distance) i++;
            var d = points[i] - points[i - 1];
            yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            return Vector3.Lerp(points[i - 1], points[i], Mathf.InverseLerp(lengths[i - 1], lengths[i], distance));
        }
    }

    /// <summary>Um carro, van ou ônibus de teto aberto, com bancos e passageiros de verdade.</summary>
    sealed class Veiculo
    {
        /// <summary>Onde fica a abertura do teto e os bancos de cada modelo.</summary>
        sealed class Forma
        {
            public string Model;
            public float Height, Length, Half, Back, Front, Cut, Floor, Rim, Outer, FirstRow, Step, Deep, ArrowZ, ArrowY, ArrowSize, SymbolZ;
            public int Seats;
            public Vector3 Scale;
        }

        static readonly Forma Small = new Forma
        {
            // Conversível: some tudo acima das portas, menos o para-brisa.
            Model = "carro", Seats = 4, Height = 1.42f, Length = 3.72f, Scale = new Vector3(.93f, .93f, .93f), Half = .64f, Back = -1.32f, Front = .2f, Cut = .93f, Floor = .4f, Rim = .925f,
            Outer = .82f, FirstRow = -.17f, Step = .74f, Deep = .52f, ArrowZ = 1.2f, ArrowY = .98f, ArrowSize = .95f, SymbolZ = -1.58f
        };
        static readonly Forma Van = new Forma
        {
            // O furgão é mais alto e largo que o carro, para reconhecer de longe.
            Model = "van", Seats = 6, Height = 2.34f, Length = 4.3f, Scale = new Vector3(.94f, 1.12f, 1.04f), Half = .66f, Back = -1.98f, Front = -.2f, Cut = 1.9f, Floor = 1.72f, Rim = 2.29f,
            Outer = .72f, FirstRow = -.52f, Step = .585f, Deep = .46f, ArrowZ = .22f, ArrowY = 2.37f, ArrowSize = .86f, SymbolZ = -1.95f
        };
        static readonly Forma Bus = new Forma
        {
            Model = "onibus", Seats = 10, Height = 2.42f, Length = 6.27f, Scale = Vector3.one, Half = .7f, Back = -2.72f, Front = 1.66f, Cut = 1.9f, Floor = 1.66f, Rim = 2.23f,
            Outer = .76f, FirstRow = 1.2f, Step = .86f, Deep = .56f, ArrowZ = 2.38f, ArrowY = 2.29f, ArrowSize = 1.15f, SymbolZ = -2.92f
        };

        /// <summary>Opção do menu para quem confunde cores: mostra também o símbolo de cada cor.</summary>
        public static bool Symbols;

        static readonly Dictionary<(string, int), Mesh> cabins = new Dictionary<(string, int), Mesh>();
        static readonly Color[] Skin = { Malha.Fixed(.93f, .72f, .56f), Malha.Fixed(.55f, .36f, .24f), Malha.Fixed(.82f, .60f, .43f), Malha.Fixed(.38f, .24f, .17f) };
        static readonly Color[] Hair = { Malha.Fixed(.10f, .07f, .05f), Malha.Fixed(.32f, .18f, .09f), Malha.Fixed(.06f, .06f, .07f), Malha.Fixed(.68f, .48f, .22f), Malha.Fixed(.45f, .43f, .42f) };

        public readonly Car Car;
        public readonly GameObject Go;
        public float Height => form.Height;
        public float Length => form.Length;
        readonly Forma form;
        readonly GameObject arrow;
        readonly Material paint, lid;
        readonly MeshFilter people;
        readonly Renderer peopleRenderer, symbol;
        int shown = -1;

        public Veiculo(Car car, Transform parent)
        {
            Car = car;
            form = car.Capacity >= 10 ? Bus : car.Capacity >= 6 ? Van : Small;
            Go = new GameObject(form.Model + car.Id);
            Go.transform.SetParent(parent, false);
            paint = Modelos.Material("Veiculo", Modelos.Texture("M/Veiculos/" + form.Model), Color.white);
            bool convertible = form == Small;
            paint.SetVector("_Corte", convertible ? new Vector4(2, -3, form.Front, form.Cut) : new Vector4(form.Half, form.Back, form.Front, form.Cut));
            paint.SetVector("_Escala", form.Scale);
            Modelos.Object("lataria", Modelos.Load("Veiculos/" + form.Model), paint, Go.transform).transform.localScale = form.Scale;
            Modelos.Object("bancos", Cabin(form), Malha.Tint(Color.white), Go.transform, false);
            if (convertible)
            {
                // Tampa atrás dos bancos, da cor do carro.
                lid = Modelos.Material("Veiculo", Texture2D.whiteTexture, Color.white);
                Modelos.Object("tampa", Lid, lid, Go.transform, false);
            }
            var inside = Modelos.Object("passageiros", null, Malha.Tint(Color.white), Go.transform, false);
            people = inside.GetComponent<MeshFilter>();
            peopleRenderer = inside.GetComponent<Renderer>();

            // A única marca do veículo: para onde ele anda.
            arrow = Modelos.Mark("seta", Color.white, Go.transform, 0, form.ArrowY, form.ArrowZ, form.ArrowSize, form.ArrowSize, 11);
            if (Symbols)
                symbol = Modelos.Mark("s" + car.Color, Color.white, Go.transform, 0, form.Rim + .1f, form.SymbolZ, .62f, .62f, 12).GetComponent<Renderer>();
        }

        static Mesh lidMesh;
        static Mesh Lid => lidMesh != null ? lidMesh : lidMesh = new Malha()
            .Round(new Vector3(0, .86f, -1.57f), new Vector3(1.42f, .22f, .56f), .1f, Color.white).Build();

        static Vector3 Seat(Forma f, int i) => new Vector3(i % 2 == 0 ? -.33f : .33f, f.Floor, f.FirstRow - i / 2 * f.Step);

        /// <summary>Interior escuro, moldura e bancos vazios, numa malha só por modelo.</summary>
        static Mesh Cabin(Forma f)
        {
            if (cabins.TryGetValue((f.Model, -1), out var mesh)) return mesh;
            Color dark = Malha.Fixed(.10f, .10f, .11f), trim = Malha.Fixed(.055f, .055f, .06f), leather = Malha.Fixed(.70f, .60f, .47f), shade = Malha.Fixed(.60f, .50f, .38f);
            var m = new Malha();
            float middle = (f.Back + f.Front) / 2, length = f.Front - f.Back, high = f.Rim - f.Floor, reach = f == Small ? .34f : 0;
            // No carro, o piso continua por baixo do para-brisa até o painel.
            m.Box(new Vector3(0, f.Floor + high / 2, middle + reach / 2), new Vector3(f.Half * 2, high, length + reach), dark, null, true);
            float edge = f.Outer - f.Half;
            foreach (int side in new[] { -1, 1 })
                m.Round(new Vector3(side * (f.Half + edge / 2), f.Rim - .02f, middle), new Vector3(edge, .1f, length + (f == Small ? 0 : edge * 2)), .045f, trim);
            m.Round(new Vector3(0, f.Rim - .02f, f.Back - edge / 2), new Vector3(f.Outer * 2, .1f, edge), .045f, trim);
            if (f == Small)
            {
                m.Round(new Vector3(0, f.Rim - .12f, f.Front + .26f), new Vector3(1.24f, .3f, .3f), .1f, trim);             // painel
                m.Round(new Vector3(-.33f, f.Rim - .03f, f.Front + .06f), new Vector3(.36f, .34f, .06f), .17f, trim, Quaternion.Euler(-25, 0, 0)); // volante
            }
            else m.Round(new Vector3(0, f.Rim - .02f, f.Front + edge / 2), new Vector3(f.Outer * 2, .1f, edge), .045f, trim);
            for (int i = 0; i < f.Seats; i++)
            {
                var s = Seat(f, i);
                float d = f.Deep;
                m.Round(s + new Vector3(0, .16f, .02f), new Vector3(.55f, .2f, d), .08f, leather);
                m.Round(s + new Vector3(0, .36f, -d / 2 + .02f), new Vector3(.53f, .52f, .15f), .07f, shade, Quaternion.Euler(-8, 0, 0));
                m.Round(s + new Vector3(0, .64f, -d / 2 - .03f), new Vector3(.27f, .16f, .12f), .06f, leather);
            }
            return cabins[(f.Model, -1)] = m.Build();
        }

        /// <summary>Os primeiros passageiros sentados. A roupa recebe a cor do veículo.</summary>
        static Mesh People(Forma f, int count)
        {
            if (count == 0) return null;
            if (cabins.TryGetValue((f.Model, count), out var mesh)) return mesh;
            var m = new Malha();
            for (int i = 0; i < count; i++)
            {
                var s = Seat(f, i) + new Vector3(0, 0, -.04f);
                Color skin = Skin[i * 3 % Skin.Length], hair = Hair[(i * 2 + 1) % Hair.Length], shirt = Color.white, sleeve = new Color(.86f, .86f, .86f, 1);
                m.Round(s + new Vector3(0, .42f, 0), new Vector3(.5f, .48f, .3f), .14f, shirt);
                foreach (int side in new[] { -1, 1 })
                {
                    m.Round(s + new Vector3(side * .235f, .41f, .07f), new Vector3(.13f, .15f, .36f), .065f, sleeve, Quaternion.Euler(28, 0, 0));
                    m.Round(s + new Vector3(side * .20f, .32f, .25f), new Vector3(.1f, .1f, .12f), .05f, skin);
                }
                m.Round(s + new Vector3(0, .78f, .02f), new Vector3(.31f, .35f, .33f), .17f, skin);
                m.Round(s + new Vector3(0, .85f, -.04f), new Vector3(.35f, .29f, .32f), .17f, hair);
                if (i % 3 == 1) m.Round(s + new Vector3(0, .68f, -.12f), new Vector3(.27f, .3f, .12f), .06f, hair); // cabelo comprido
            }
            return cabins[(f.Model, count)] = m.Build();
        }

        public void Paint(Color color, bool mystery, float light)
        {
            SetPaint(color, light);
            if (symbol != null) symbol.sharedMaterial.mainTexture = Modelos.Ui(mystery ? "s6" : "s" + Car.Color);
        }

        /// <summary>Para os veículos parados do refúgio, que não vão a lugar nenhum.</summary>
        public void HideArrow() => arrow.SetActive(false);

        void SetPaint(Color color, float light)
        {
            paint.color = color;
            paint.SetFloat("_Brilho", light);
            if (lid == null) return;
            lid.color = color * .85f;
            lid.SetFloat("_Brilho", light);
        }

        /// <summary>Mistura uma cor de aviso à pintura.</summary>
        public void Glow(Color color, float amount) => SetPaint(Color.Lerp(paint.color, color, amount), 1 + amount * .5f);

        public void Fill(int filled, Color color)
        {
            if (filled == shown) return;
            shown = filled;
            people.sharedMesh = People(form, Mathf.Min(filled, form.Seats));
            peopleRenderer.sharedMaterial = Malha.Tint(Color.Lerp(color, Color.white, .18f) * 1.25f);
        }

        public void Place(Vector3 position, float yaw, float tilt = 0, float roll = 0)
        {
            Go.transform.localPosition = position;
            Go.transform.localRotation = Quaternion.Euler(tilt, yaw, roll);
        }
    }
}
