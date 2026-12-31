using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

namespace FugaLotada.Game
{
    /// <summary>Efeitos e músicas gravados, em Resources/Som (ver CREDITOS.md).</summary>
    sealed class Sfx
    {
        // Volume e variações de cada acontecimento.
        static readonly Dictionary<string, (float volume, string[] clips)> Events = new Dictionary<string, (float, string[])>
        {
            { "clique", (.5f, new[] { "clique" }) },
            { "motor", (.6f, new[] { "motor" }) },
            { "buzina", (.7f, new[] { "buzina" }) },
            { "porta", (.35f, new[] { "porta" }) },
            { "partida", (.5f, new[] { "partida" }) },
            { "espera", (.4f, new[] { "motor" }) },
            { "horda", (.6f, new[] { "zumbi1", "zumbi2", "zumbi3", "zumbi4", "zumbi5", "horda" }) },
            { "zumbi", (.7f, new[] { "zumbi2", "zumbi4" }) },
            { "ataque", (.9f, new[] { "gritos" }) },
            { "mordida", (.6f, new[] { "ataque1", "ataque2", "grito1" }) },
            { "moeda", (.6f, new[] { "moeda" }) },
            { "vitoria", (.7f, new[] { "vitoria" }) },
            { "combo", (.75f, new[] { "moeda" }) },
            { "conta", (.22f, new[] { "moeda" }) },
            { "alarme", (.6f, new[] { "alarme" }) },
            { "trovao", (.8f, new[] { "trovao" }) },
            { "portao", (.6f, new[] { "portao" }) },
            { "sinalizador", (.7f, new[] { "sinalizador" }) },
            { "barricada", (.8f, new[] { "barricada" }) },
            { "extintor", (.7f, new[] { "extintor" }) },
            { "impacto", (1f, new[] { "impacto1", "impacto2" }) },
            { "dor", (.7f, new[] { "dor1", "dor2" }) },
            { "obra", (.6f, new[] { "obra" }) },
            { "fim", (.7f, new[] { "fim" }) }
        };

        readonly AudioSource source, tuned;
        readonly Dictionary<string, AudioSource> music = new Dictionary<string, AudioSource>();
        readonly Dictionary<string, float> last = new Dictionary<string, float>();
        bool muted;
        string playing = "";

        public bool Muted
        {
            get => muted;
            set { muted = value; AudioListener.volume = value ? 0 : 1; }
        }

        public Sfx(GameObject owner)
        {
            source = owner.AddComponent<AudioSource>();
            tuned = owner.AddComponent<AudioSource>();
            foreach (var name in new[] { "m_menu", "m_jogo", "m_perigo", "gemidos", "chuva" })
            {
                var m = owner.AddComponent<AudioSource>();
                if (name != "m_menu" && name != "m_jogo") m.clip = Resources.Load<AudioClip>("Som/" + name);
                m.loop = true;
                m.volume = 0;
                m.playOnAwake = false;
                music[name] = m;
            }
            Fetch("m_menu"); Fetch("m_jogo");
        }

        /// <summary>As duas músicas longas chegam com o jogo já aberto. Se faltarem, o jogo segue sem elas.</summary>
        void Fetch(string name)
        {
            string path = Application.streamingAssetsPath + "/" + name + ".mp3";
            if (!path.Contains("://")) path = "file://" + path;
            var request = UnityWebRequestMultimedia.GetAudioClip(path, AudioType.MPEG);
            ((DownloadHandlerAudioClip)request.downloadHandler).compressed = true;
            request.SendWebRequest().completed += _ =>
            {
                if (request.result == UnityWebRequest.Result.Success) music[name].clip = DownloadHandlerAudioClip.GetContent(request);
                else Debug.LogWarning("Sem a música " + name + ": " + request.error);
                request.Dispose();
            };
        }

        public void Music(string name) => playing = name;

        /// <summary>Troca as músicas aos poucos; groans é o volume dos gemidos ao fundo.</summary>
        public void Update(float dt, float groans, bool rain)
        {
            foreach (var pair in music)
            {
                if (pair.Value.clip == null) continue;
                float target = pair.Key == "gemidos" ? groans * .35f : pair.Key == "chuva" ? rain ? .22f : 0 : pair.Key == playing ? .3f : 0;
                var m = pair.Value;
                m.volume = Mathf.MoveTowards(m.volume, target, dt * (pair.Key == "m_perigo" && target > 0 ? .9f : .3f)); // o perigo entra depressa
                if (m.volume > 0 && !m.isPlaying) m.Play();
                else if (m.volume <= 0 && m.isPlaying) m.Stop();
            }
        }

        public void Play(string name, float pitch = 1)
        {
            // Muitos embarques juntos não devem virar uma metralhadora de sons.
            if (last.TryGetValue(name, out float t) && Time.unscaledTime - t < .07f) return;
            last[name] = Time.unscaledTime;
            var e = Events[name];
            var clip = Resources.Load<AudioClip>("Som/" + e.clips[Random.Range(0, e.clips.Length)]);
            if (pitch != 1) tuned.pitch = pitch;
            (pitch != 1 ? tuned : source).PlayOneShot(clip, e.volume);
        }
    }
}
