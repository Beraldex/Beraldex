using FugaLotada.Core;
using UnityEngine;

namespace FugaLotada.Game
{
    sealed class PrefsStore : IStore
    {
        public int Get(string key, int fallback) => PlayerPrefs.GetInt(key, fallback);
        public void Set(string key, int value) => PlayerPrefs.SetInt(key, value);
    }
}
