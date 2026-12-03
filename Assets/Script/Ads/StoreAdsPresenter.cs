using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Connects the Store UI panel to AdsManager for showing the bottom-center Banner ad
/// and handling the "Watch Ad for 50 Gems" button.
/// </summary>
public class StoreAdsPresenter : MonoBehaviour
{
    #region Variables & Properties
    [field: Header("UI References")]
    [field: SerializeField] public Button WatchAdButton { get; private set; }
    [field: SerializeField] public TextMeshProUGUI WatchAdButtonText { get; private set; }

    [field: Header("Labels")]
    [field: SerializeField] public string ReadyLabelFormat { get; private set; } = DefaultReadyLabelFormat;
    [field: SerializeField] public string LoadingLabel { get; private set; } = DefaultLoadingLabel;

    private const string DefaultReadyLabelFormat = "FREE {0} GEM";
    private const string DefaultLoadingLabel = "LOADING...";
    private const int FallbackRewardAmount = 0;

    private bool _isSubscribed;
    #endregion

    #region Unity Lifecycle Methods
    private void OnEnable()
    {
        SubscribeEvents();

        AdsManager adsManager = AdsManager.Instance;
        adsManager.ShowBanner();
        adsManager.LoadRewardedAd();

        RefreshWatchAdButton(adsManager.CanShowRewardedInCurrentMode);
    }

    private void OnDisable()
    {
        UnsubscribeEvents();

        if (AdsManager.HasInstance)
        {
            AdsManager.Instance.HideBanner();
        }
    }
    #endregion

    #region Public Methods
    /// <summary>
    /// Updates the Watch Ad button interactability and label based on ad readiness.
    /// </summary>
    public void RefreshWatchAdButton(bool isAdReady)
    {
        if (WatchAdButton != null)
        {
            WatchAdButton.interactable = isAdReady;
        }

        if (WatchAdButtonText != null)
        {
            int rewardAmount = AdsManager.HasInstance
                ? AdsManager.Instance.RewardGemAmount
                : FallbackRewardAmount;

            WatchAdButtonText.text = isAdReady
                ? string.Format(ReadyLabelFormat, rewardAmount)
                : LoadingLabel;
        }
    }
    #endregion

    #region Private Methods
    private void SubscribeEvents()
    {
        if (_isSubscribed) return;

        if (WatchAdButton != null)
        {
            WatchAdButton.onClick.AddListener(HandleWatchAdClicked);
        }

        AdsManager adsManager = AdsManager.Instance;
        adsManager.OnRewardedAdAvailabilityChanged += HandleRewardedAvailabilityChanged;
        adsManager.OnRewardedAdCompleted += HandleRewardedCompleted;
        adsManager.OnRewardedAdFailed += HandleRewardedFailed;

        _isSubscribed = true;
    }

    private void UnsubscribeEvents()
    {
        if (!_isSubscribed) return;

        if (WatchAdButton != null)
        {
            WatchAdButton.onClick.RemoveListener(HandleWatchAdClicked);
        }

        if (AdsManager.HasInstance)
        {
            AdsManager adsManager = AdsManager.Instance;
            adsManager.OnRewardedAdAvailabilityChanged -= HandleRewardedAvailabilityChanged;
            adsManager.OnRewardedAdCompleted -= HandleRewardedCompleted;
            adsManager.OnRewardedAdFailed -= HandleRewardedFailed;
        }

        _isSubscribed = false;
    }

    private void HandleWatchAdClicked()
    {
        if (WatchAdButton != null)
        {
            WatchAdButton.interactable = false;
        }

        AdsManager.Instance.ShowRewardedAd();
    }

    private void HandleRewardedAvailabilityChanged(bool isReady)
    {
        bool canShow = isReady || (AdsManager.HasInstance && AdsManager.Instance.CanShowRewardedInCurrentMode);
        RefreshWatchAdButton(canShow);
    }

    private void HandleRewardedCompleted(int rewardAmount)
    {
        RefreshWatchAdButton(AdsManager.HasInstance && AdsManager.Instance.CanShowRewardedInCurrentMode);
    }

    private void HandleRewardedFailed(string errorMessage)
    {
        RefreshWatchAdButton(AdsManager.HasInstance && AdsManager.Instance.CanShowRewardedInCurrentMode);
    }
    #endregion
}
