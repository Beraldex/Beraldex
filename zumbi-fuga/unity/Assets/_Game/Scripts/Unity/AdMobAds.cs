#if FUGA_ADMOB
using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>
    /// Anúncio com recompensa do AdMob, com o formulário de consentimento (UMP).
    /// Só é compilado se o pacote com.google.ads.mobile estiver instalado.
    /// </summary>
    sealed class AdMobAds : IRewardedAds
    {
        // IDs de TESTE do Google. Troque pelos da sua conta só na versão de publicação.
#if UNITY_IOS
        const string AdUnitId = "ca-app-pub-3940256099942544/1712485313";
#else
        const string AdUnitId = "ca-app-pub-3940256099942544/5224354917";
#endif

        RewardedAd ad;
        bool initialized, loading;

        public bool Overlay => false;
        public float Remaining => 0;
        public void Cancel() { }
        public void Tick() { }

        public bool PrivacyOptionsRequired =>
            ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

        public AdMobAds()
        {
            MobileAdsEventExecutor.Initialize(); // sem isto a fila de eventos nunca roda
            ConsentInformation.Update(new ConsentRequestParameters(), error =>
                MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    if (error != null)
                    {
                        Debug.LogWarning(error.Message);
                        Initialize(); // usa o consentimento de uma sessão anterior, se houver
                        return;
                    }
                    ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
                        MobileAdsEventExecutor.ExecuteInUpdate(Initialize));
                }));
        }

        public void ShowPrivacyOptions() => ConsentForm.ShowPrivacyOptionsForm(error =>
        {
            if (error != null) Debug.LogWarning(error.Message);
        });

        void Initialize()
        {
            if (initialized || !ConsentInformation.CanRequestAds()) return;
            initialized = true;
            MobileAds.Initialize(status => MobileAdsEventExecutor.ExecuteInUpdate(Load));
        }

        void Load()
        {
            if (!initialized || loading) return;
            loading = true;
            ad?.Destroy();
            ad = null;
            RewardedAd.Load(AdUnitId, new AdRequest(), (loaded, error) =>
                MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    loading = false;
                    if (error != null || loaded == null)
                    {
                        Debug.LogWarning("Anúncio não carregou: " + error);
                        return;
                    }
                    ad = loaded;
                    ad.OnAdFullScreenContentClosed += () => MobileAdsEventExecutor.ExecuteInUpdate(Load);
                    ad.OnAdFullScreenContentFailed += e => MobileAdsEventExecutor.ExecuteInUpdate(Load);
                }));
        }

        public bool Show(Action onReward)
        {
            if (ad == null || !ad.CanShowAd())
            {
                Initialize();
                Load();
                return false;
            }
            ad.Show(reward => MobileAdsEventExecutor.ExecuteInUpdate(onReward));
            return true;
        }
    }
}
#endif
