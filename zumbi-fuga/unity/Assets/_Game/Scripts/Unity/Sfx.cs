using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>Sons sintetizados para o protótipo (sem arquivos nem licenças).</summary>
    sealed class Sfx
    {
        readonly AudioSource source;
        public readonly AudioClip Honk, Engine, Board, Win, Lose;
        public bool Muted;

        public Sfx(GameObject owner)
        {
            source = owner.AddComponent<AudioSource>();
            Honk = Make("honk", 0.25f, t => Square(t, 392) * 0.5f + Square(t, 494) * 0.5f);
            Engine = Make("engine", 0.35f, t => Square(t, 70 + 120 * t));
            Board = Make("board", 0.08f, t => Sine(t, 880 + 2000 * t));
            Win = Make("win", 0.6f, t => Sine(t, t < 0.2f ? 523 : t < 0.4f ? 659 : 784));
            Lose = Make("lose", 0.8f, t => Square(t, 160 - 90 * t));
        }

        static float Sine(float t, float hz) => Mathf.Sin(2 * Mathf.PI * hz * t);
        static float Square(float t, float hz) => Mathf.Sign(Sine(t, hz)) * 0.6f;

        static AudioClip Make(string name, float seconds, System.Func<float, float> wave)
        {
            const int rate = 22050;
            var data = new float[(int)(rate * seconds)];
            for (int i = 0; i < data.Length; i++)
                data[i] = wave((float)i / rate) * 0.25f * (1f - (float)i / data.Length);
            var clip = AudioClip.Create(name, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public void Play(AudioClip clip)
        {
            if (!Muted) source.PlayOneShot(clip);
        }
    }
}
