using System.Runtime.InteropServices;
using FugaLotada.Core;
using UnityEngine;

namespace FugaLotada.Game
{
    sealed class PrefsStore : IStore
    {
        /// <summary>Nome do jogo até dezembro de 2026; o progresso antigo ficou guardado com ele no Windows.</summary>
        const string OldName = "Fuga Lotada";

        /// <summary>Para testar dois jogadores no mesmo PC: -perfil 2 usa um progresso separado.</summary>
        static readonly string Prefix = WebTransport.Argument("perfil") is string p ? "perfil" + p + "_" : "";

        public int Get(string key, int fallback) => PlayerPrefs.GetInt(Prefix + key, fallback);
        public void Set(string key, int value) => PlayerPrefs.SetInt(Prefix + key, value);
        public string GetText(string key) => PlayerPrefs.GetString(Prefix + key, "");
        public void SetText(string key, string value) => PlayerPrefs.SetString(Prefix + key, value);

        /// <summary>Traz moedas, estrelas e fases de quando o jogo tinha o nome antigo. Roda uma vez só.</summary>
        public static void BringOldProgress()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (PlayerPrefs.HasKey("moved") || Application.productName == OldName) return;
            PlayerPrefs.SetInt("moved", 1);
            if (PlayerPrefs.HasKey("unlocked")) return;
            string path = "Software\\" + Application.companyName + "\\" + OldName;
            foreach (var key in new[] { "coins", "streak", "rescued", "unlocked", "pending", "dailyDay", "dailyRun", "language", "muted" })
                Copy(path, key);
            for (int level = 1; level <= 100; level++) Copy(path, "stars" + level);
            PlayerPrefs.Save();
#endif
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
        static extern int RegGetValueW(System.IntPtr root, string path, string name, uint flags, System.IntPtr type, out int data, ref int size);

        static void Copy(string path, string key)
        {
            // O Unity guarda cada valor com o nome seguido de um código calculado dele.
            uint hash = 5381;
            foreach (char c in key) hash = hash * 33 ^ c;
            int size = 4;
            var currentUser = new System.IntPtr(unchecked((int)0x80000001));
            if (RegGetValueW(currentUser, path, key + "_h" + hash, 0x10, System.IntPtr.Zero, out int value, ref size) == 0)
                PlayerPrefs.SetInt(key, value);
        }
#endif
    }
}
