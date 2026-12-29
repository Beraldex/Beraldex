using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>Sons sintetizados para o protótipo (sem arquivos nem licenças).</summary>
    sealed class Sfx
    {
        readonly AudioSource source;
        public readonly AudioClip Honk, Engine, Board, Win, Lose;
        readonly AudioSource music;
        bool muted;

        public bool Muted
        {
            get => muted;
            set
            {
                muted = value;
                music.mute = value;
            }
        }

        public Sfx(GameObject owner)
        {
            source = owner.AddComponent<AudioSource>();
            music = owner.AddComponent<AudioSource>();
            music.clip = Music();
            music.loop = true;
            music.volume = 0.35f;
            music.Play();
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

        /// <summary>Laço de 8 compassos em lá menor: baixo pulsando e um arpejo leve.</summary>
        static AudioClip Music()
        {
            const int rate = 22050;
            const float beat = 0.25f;
            float[] roots = { 110f, 110f, 87.31f, 87.31f, 130.81f, 130.81f, 98f, 82.41f };
            bool[] minor = { true, true, false, false, false, false, false, true };
            var data = new float[(int)(rate * beat * 8 * roots.Length)];
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / rate;
                int step = (int)(t / beat), bar = step / 8 % roots.Length;
                float local = t % beat / beat;
                float third = minor[bar] ? 1.1892f : 1.2599f;
                float[] arpeggio = { 2f, 2f * third, 3f, 4f, 3f, 2f * third, 3f, 2f * third };
                float bass = step % 2 == 0 ? Sine(t, roots[bar]) * (1 - local) : 0;
                float lead = Sine(t, roots[bar] * 2 * arpeggio[step % 8]) * (1 - local) * (1 - local);
                data[i] = bass * 0.22f + lead * 0.09f;
            }
            var clip = AudioClip.Create("music", data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public void Play(AudioClip clip)
        {
            if (!Muted) source.PlayOneShot(clip);
        }
    }
}
