using System;
using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>
    /// Ocupa o lugar do anúncio com recompensa até o SDK ser integrado.
    /// Só aparece quando o jogador pede uma ajuda.
    /// </summary>
    sealed class FakeAds
    {
        const float Duration = 3f;
        Action reward;
        float endsAt;

        public bool Showing => reward != null;
        public float Remaining => Mathf.Max(0, endsAt - Time.unscaledTime);

        public void Show(Action onReward)
        {
            reward = onReward;
            endsAt = Time.unscaledTime + Duration;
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
