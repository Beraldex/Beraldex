using System.Collections.Generic;
using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>Partículas simples: poeira, fumaça, faíscas e as setas do caminho.</summary>
    sealed class Efeitos
    {
        sealed class Grao
        {
            public GameObject Go;
            public Material Paint;
            public Vector3 From, Speed;
            public Color Color;
            public float Start, Life, Size, Grow, Fall;
        }

        readonly List<Grao> live = new List<Grao>();
        readonly Stack<Grao> free = new Stack<Grao>();
        readonly Transform root;
        readonly Camera camera;

        public Efeitos(Transform root, Camera camera) { this.root = root; this.camera = camera; }

        /// <summary>grow: tamanho final em relação ao inicial. flat: yaw no chão, ou null para virar para a câmera.</summary>
        public void Add(string texture, Vector3 at, Vector3 speed, Color color, float life, float size, float grow = 1, float fall = 0, float delay = 0, float? flat = null)
        {
            if (live.Count > 260) return;
            Grao g;
            if (free.Count > 0) g = free.Pop();
            else
            {
                g = new Grao { Go = Modelos.Mark(texture, color, root, 0, 0, 0, 1, 1, 60) };
                g.Paint = g.Go.GetComponent<Renderer>().sharedMaterial;
            }
            g.Paint.mainTexture = Modelos.Ui(texture);
            g.From = at; g.Speed = speed; g.Color = color; g.Start = Time.unscaledTime + delay; g.Life = life;
            g.Size = size; g.Grow = grow; g.Fall = fall;
            g.Go.transform.rotation = flat.HasValue ? Quaternion.Euler(0, flat.Value, 0)
                : Quaternion.LookRotation(camera.transform.up, -camera.transform.forward);
            g.Go.SetActive(false);
            live.Add(g);
        }

        public void Dust(Vector3 at, int count, Color color, float size)
        {
            for (int i = 0; i < count; i++)
                Add("brilho", at + Flat(.5f), Flat(1.6f) + Vector3.up * Random.Range(.3f, 1f), color, Random.Range(.45f, .8f), size * Random.Range(.7f, 1.2f), 2.4f);
        }

        /// <summary>Explosão de faíscas e confetes na cor dada.</summary>
        public void Burst(Vector3 at, int count, Color color, float power)
        {
            for (int i = 0; i < count; i++)
            {
                var c = i % 3 == 0 ? Color.white : i % 3 == 1 ? new Color(1, .8f, .25f) : color;
                Add(i % 2 == 0 ? "estrela" : "disco", at, (Flat(1).normalized * Random.Range(.4f, 1) + Vector3.up * Random.Range(.7f, 1.5f)) * power, c,
                    Random.Range(.6f, 1.05f), Random.Range(.25f, .55f), .3f, 13);
            }
        }

        static Vector3 Flat(float r) => new Vector3(Random.Range(-r, r), 0, Random.Range(-r, r));

        public void Clear()
        {
            foreach (var g in live) { g.Go.SetActive(false); free.Push(g); }
            live.Clear();
        }

        public void Update(float now)
        {
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var g = live[i];
                float t = (now - g.Start) / g.Life;
                if (t < 0) continue;
                if (t >= 1) { g.Go.SetActive(false); free.Push(g); live.RemoveAt(i); continue; }
                if (!g.Go.activeSelf) g.Go.SetActive(true);
                float s = t * g.Life;
                g.Go.transform.localPosition = g.From + g.Speed * s + Vector3.down * (g.Fall * s * s / 2);
                g.Go.transform.localScale = Vector3.one * (g.Size * Mathf.Lerp(1, g.Grow, t));
                g.Paint.color = new Color(g.Color.r, g.Color.g, g.Color.b, g.Color.a * Mathf.Clamp01((1 - t) * 1.8f));
            }
        }
    }
}
