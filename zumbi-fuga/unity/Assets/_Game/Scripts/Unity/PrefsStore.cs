using System;
using System.Runtime.InteropServices;
using System.Text;
using FugaLotada.Core;
using UnityEngine;

namespace FugaLotada.Game
{
    sealed class PrefsStore : IStore
    {
        /// <summary>Nomes que o jogo já teve, do mais novo ao mais antigo: no Windows o progresso fica guardado com o nome.</summary>
        static readonly string[] OldNames = { "Honk of the Dead", "Fuga Lotada" };

        /// <summary>Para testar dois jogadores no mesmo PC: -perfil 2 usa um progresso separado.</summary>
        static readonly string Prefix = WebTransport.Argument("perfil") is string p ? "perfil" + p + "_" : "";

        public int Get(string key, int fallback) => PlayerPrefs.GetInt(Prefix + key, fallback);
        public void Set(string key, int value) => PlayerPrefs.SetInt(Prefix + key, value);
        public string GetText(string key) => PlayerPrefs.GetString(Prefix + key, "");
        public void SetText(string key, string value) => PlayerPrefs.SetString(Prefix + key, value);

        /// <summary>
        /// Traz todo o progresso de quando o jogo tinha outro nome, sem mexer no que estava lá. Roda uma vez só.
        /// No navegador não precisa: lá o progresso fica guardado pelo endereço do site.
        /// </summary>
        public static void BringOldProgress()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (PlayerPrefs.HasKey("moved") || Application.productName != "Outbreak Lot") return;
            if (!PlayerPrefs.HasKey("unlocked"))
                foreach (string name in OldNames)
                    if (Bring("Software\\" + Application.companyName + "\\" + name)) break;
            PlayerPrefs.SetInt("moved", 1);
            PlayerPrefs.Save();
#endif
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
        static extern int RegOpenKeyExW(IntPtr root, string path, uint options, uint access, out IntPtr key);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
        static extern int RegEnumValueW(IntPtr key, uint index, StringBuilder name, ref int nameSize, IntPtr reserved, out uint type, byte[] data, ref int size);
        [DllImport("advapi32.dll")] static extern int RegCloseKey(IntPtr key);

        static bool Bring(string path)
        {
            const uint Read = 0x20019, Binary = 3, Number = 4;
            const int MoreData = 234;
            var currentUser = new IntPtr(unchecked((int)0x80000001));
            if (RegOpenKeyExW(currentUser, path, 0, Read, out IntPtr old) != 0) return false;
            int found = 0;
            var data = new byte[1 << 20];
            try
            {
                for (uint i = 0; ; i++)
                {
                    var name = new StringBuilder(1024);
                    int nameSize = name.Capacity, size = data.Length;
                    int result = RegEnumValueW(old, i, name, ref nameSize, IntPtr.Zero, out uint type, data, ref size);
                    if (result == MoreData) continue;
                    if (result != 0) break;
                    // O Unity guarda cada valor com o nome seguido de "_h" e um código calculado dele.
                    string key = name.ToString();
                    int cut = key.LastIndexOf("_h", StringComparison.Ordinal);
                    if (cut <= 0) continue;
                    key = key.Substring(0, cut);
                    // O tamanho da janela e afins são do Unity, não do jogador.
                    if (key.StartsWith("unity.", StringComparison.OrdinalIgnoreCase) || key.StartsWith("Screenmanager", StringComparison.Ordinal)) continue;
                    if (type == Number && size == 4) PlayerPrefs.SetInt(key, BitConverter.ToInt32(data, 0));
                    else if (type == Number && size == 8) PlayerPrefs.SetFloat(key, (float)BitConverter.ToDouble(data, 0));
                    else if (type == Binary && size > 0) PlayerPrefs.SetString(key, Encoding.UTF8.GetString(data, 0, data[size - 1] == 0 ? size - 1 : size));
                    else continue;
                    found++;
                }
            }
            finally { RegCloseKey(old); }
            return found > 0;
        }
#endif
    }
}
