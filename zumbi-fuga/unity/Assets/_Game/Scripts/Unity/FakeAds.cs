using System;
using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>
    /// Ocupa o lugar do anúncio quando o plugin do AdMob não está instalado (e no editor).
    /// Só aparece quando o jogador pede uma ajuda.
    /// </summary>
    sealed class FakeAds : IRewardedAds
    {
        const float Duration = 3f;
        Action reward;
        float endsAt;

        public bool Overlay => reward != null;
        public bool PrivacyOptionsRequired => false;
        public void ShowPrivacyOptions() { }
        public float Remaining => Mathf.Max(0, endsAt - Time.unscaledTime);

        public bool Show(Action onReward)
        {
            reward = onReward;
            endsAt = Time.unscaledTime + Duration;
            return true;
        }

        public void Cancel() => reward = null;

        public void Tick()
        {
            if (reward == null || Time.unscaledTime < endsAt) return;
            var done = reward;
            reward = null;
            done();
        }
    }
}
