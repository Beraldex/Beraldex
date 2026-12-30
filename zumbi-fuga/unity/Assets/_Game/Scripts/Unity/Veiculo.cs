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

        public Vector3 At(float distance, out float yaw)
        {
            int i = 1;
            while (i < points.Count - 1 && lengths[i] < distance) i++;
            var d = points[i] - points[i - 1];
            yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            return Vector3.Lerp(points[i - 1], points[i], Mathf.InverseLerp(lengths[i - 1], lengths[i], distance));
        }
    }

    /// <summary>Um carro, van ou ônibus com os lugares desenhados no teto.</summary>
    sealed class Veiculo
    {
        public readonly Car Car;
        public readonly GameObject Go;
        public readonly float Height, Length;
        readonly Material paint;
        readonly List<Renderer> seats = new List<Renderer>();
        readonly Renderer symbol;
        readonly GameObject roof;
        int shown = -1;

        public Veiculo(Car car, Transform parent)
        {
            Car = car;
            string model = car.Capacity >= 10 ? "onibus" : car.Capacity >= 6 ? "van" : "carro";
            Height = car.Capacity >= 10 ? 2.42f : car.Capacity >= 6 ? 2.34f : 1.42f;
            Length = car.Capacity >= 10 ? 6.27f : car.Capacity >= 6 ? 4.3f : 3.72f;
            Go = new GameObject(model + car.Id);
            Go.transform.SetParent(parent, false);
            paint = Modelos.Material("Veiculo", Modelos.Texture("M/Veiculos/" + model), Color.white);
            var body = Modelos.Object("lataria", Modelos.Load("Veiculos/" + model), paint, Go.transform);
            // O furgão é mais alto e largo que o carro, para reconhecer de longe.
            if (model == "van") body.transform.localScale = new Vector3(.94f, 1.12f, 1.04f);
            if (model == "carro") body.transform.localScale = new Vector3(.93f, .93f, .93f);

            // Teto "aberto": fundo escuro, seta, lugares em duas filas e o símbolo da cor.
            roof = new GameObject("lugares");
            roof.transform.SetParent(Go.transform, false);
            int rows = car.Capacity / 2;
            float y = Height + .03f, step = rows == 5 ? .8f : rows == 3 ? .74f : .82f, seat = rows == 5 ? .76f : .7f;
            float middle = rows == 5 ? -.05f : rows == 3 ? -.12f : -.12f;
            float deep = rows * step + .12f;
            Modelos.Mark("cheio", new Color(.07f, .08f, .1f, .82f), roof.transform, 0, y, middle, 1.62f, deep, 10);
            for (int i = 0; i < car.Capacity; i++)
            {
                float z = middle + (rows - 1) * step / 2 - i / 2 * step;
                var s = Modelos.Mark("banco", Color.white, roof.transform, i % 2 == 0 ? -.38f : .38f, y + .02f, z, seat, seat, 11);
                seats.Add(s.GetComponent<Renderer>());
            }
            float edge = middle + deep / 2 + .42f;
            // No carro, a seta fica sobre o capô, mais baixo que o teto.
            float hood = car.Capacity == 4 ? y - .3f : y;
            Modelos.Mark("seta", Color.white, roof.transform, 0, hood + .02f, edge, .95f, .95f, 11);
            var mark = Modelos.Mark("s" + car.Color, Color.white, roof.transform, 0, y + .02f, middle - deep / 2 - .38f, .72f, .72f, 11);
            symbol = mark.GetComponent<Renderer>();
        }

        public void Paint(Color color, bool mystery, float light)
        {
            paint.color = color;
            paint.SetFloat("_Brilho", light);
            symbol.sharedMaterial.mainTexture = Modelos.Ui(mystery ? "s6" : "s" + Car.Color);
        }

        public void Fill(int filled, Color color)
        {
            if (filled == shown) return;
            shown = filled;
            for (int i = 0; i < seats.Count; i++)
            {
                seats[i].sharedMaterial.mainTexture = Modelos.Ui(i < filled ? "banco_ocupado" : "banco");
                seats[i].sharedMaterial.color = i < filled ? Color.Lerp(color, Color.white, .35f) : Color.white;
            }
        }

        public void Place(Vector3 position, float yaw)
        {
            Go.transform.localPosition = position;
            Go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        }
    }
}
