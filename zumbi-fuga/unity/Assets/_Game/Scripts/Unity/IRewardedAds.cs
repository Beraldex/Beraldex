using System;

namespace FugaLotada.Game
{
    /// <summary>Anúncio com recompensa, sempre pedido pelo jogador.</summary>
    interface IRewardedAds
    {
        /// <summary>True enquanto o próprio jogo precisa desenhar a tela do anúncio.</summary>
        bool Overlay { get; }
        float Remaining { get; }
        /// <summary>True se é preciso oferecer no menu a revisão do consentimento.</summary>
        bool PrivacyOptionsRequired { get; }
        /// <summary>Retorna false se não há anúncio disponível agora.</summary>
        bool Show(Action onReward);
        void Cancel();
        void Tick();
        void ShowPrivacyOptions();
    }
}
