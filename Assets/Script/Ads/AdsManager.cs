using System;
using Unity.Services.LevelPlay;
using UnityEngine;

/// <summary>
/// Persistent Singleton managing Unity LevelPlay SDK initialization, bottom-center Banner ads,
/// and Rewarded ads for Store Gem rewards.
/// </summary>
public class AdsManager : MonoBehaviour
{
    #region Variables & Properties
    public static AdsManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindAnyObjectByType<AdsManager>();
                if (instance == null)
                {
                    GameObject managerObject = new GameObject(nameof(AdsManager));
                    instance = managerObject.AddComponent<AdsManager>();
                }
            }
            return instance;
        }
    }

    public static bool HasInstance => instance != null;

    [field: Header("LevelPlay App Keys")]
    [field: SerializeField] public string AndroidAppKey { get; private set; } = string.Empty;
    [field: SerializeField] public string IosAppKey { get; private set; } = string.Empty;

    [field: Header("Ad Unit IDs (Android)")]
    [field: SerializeField] public string AndroidBannerAdUnitId { get; private set; } = string.Empty;
    [field: SerializeField] public string AndroidRewardedAdUnitId { get; private set; } = string.Empty;

    [field: Header("Ad Unit IDs (iOS)")]
    [field: SerializeField] public string IosBannerAdUnitId { get; private set; } = string.Empty;
    [field: SerializeField] public string IosRewardedAdUnitId { get; private set; } = string.Empty;

    [field: Header("Reward Configuration")]
    [field: SerializeField] public int RewardGemAmount { get; private set; } = DefaultRewardGemAmount;
    [field: SerializeField] public bool EnableDebugLogs { get; private set; } = true;

    [field: Header("Test Mode")]
    [field: SerializeField] public bool EnableTestMode { get; private set; } = true;
    [field: SerializeField] public bool SimulateRewardWhenUnavailableInTestMode { get; private set; } = true;

    public bool IsInitialized { get; private set; }
    public bool IsRewardedAdReady => _rewardedAd != null && _rewardedAd.IsAdReady();
    public bool CanShowRewardedInCurrentMode => IsRewardedAdReady || (EnableTestMode && SimulateRewardWhenUnavailableInTestMode);

    public event Action<bool> OnRewardedAdAvailabilityChanged;
    public event Action<int> OnRewardedAdCompleted;
    public event Action<string> OnRewardedAdFailed;

    private const int DefaultRewardGemAmount = 50;
    private const float AdRetryDelaySeconds = 30f;
    private const string LogPrefix = "[AdsManager]";
    private const string MissingAppKeyWarning = "LevelPlay App Key is not configured.";
    private const string MissingBannerIdWarning = "Banner Ad Unit ID is not configured.";
    private const string MissingRewardedIdWarning = "Rewarded Ad Unit ID is not configured.";
    private const string RewardedNotReadyMessage = "Rewarded ad is not ready yet.";
    private const string TestSuiteMetaKey = "is_test_suite";
    private const string TestSuiteMetaEnable = "enable";

    private static AdsManager instance;

    private LevelPlayBannerAd _bannerAd;
    private LevelPlayRewardedAd _rewardedAd;
    private TestAdOverlay _testOverlay;
    private bool _isInitializing;
    private bool _isBannerLoaded;
    private bool _shouldShowBanner;
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        InitializeSdk();
    }

    private void OnDestroy()
    {
        CancelInvoke();
        UnsubscribeSdkEvents();
        CleanupBannerAd();
        CleanupRewardedAd();

        if (instance == this)
        {
            instance = null;
        }
    }
    #endregion

    #region Public Methods
    /// <summary>
    /// Initializes the LevelPlay SDK if not already initialized.
    /// </summary>
    public void InitializeSdk()
    {
        if (IsInitialized || _isInitializing) return;

        string appKey = GetPlatformAppKey();
        if (string.IsNullOrWhiteSpace(appKey))
        {
            LogWarning(MissingAppKeyWarning);
            return;
        }

        _isInitializing = true;

        if (EnableTestMode)
        {
            LevelPlay.SetMetaData(TestSuiteMetaKey, TestSuiteMetaEnable);
            Log("LevelPlay Test Mode metadata enabled.");
        }

        LevelPlay.OnInitSuccess += HandleInitSuccess;
        LevelPlay.OnInitFailed += HandleInitFailed;
        LevelPlay.Init(appKey);
    }

    /// <summary>
    /// Displays the bottom-center banner ad once loaded, or shows a Test Banner in Test Mode.
    /// </summary>
    public void ShowBanner()
    {
        _shouldShowBanner = true;

        if (IsInitialized && _bannerAd != null && _isBannerLoaded)
        {
            _testOverlay?.SetBannerVisible(false);
            _bannerAd.ShowAd();
            return;
        }

        if (EnableTestMode)
        {
            GetOrCreateTestOverlay().SetBannerVisible(true);
        }

        if (IsInitialized && _bannerAd != null && !_isBannerLoaded)
        {
            _bannerAd.LoadAd();
        }
    }

    /// <summary>
    /// Hides the banner ad without destroying it.
    /// </summary>
    public void HideBanner()
    {
        _shouldShowBanner = false;
        _bannerAd?.HideAd();
        _testOverlay?.SetBannerVisible(false);
    }

    /// <summary>
    /// Requests a new rewarded ad load if initialized and not already ready.
    /// </summary>
    public void LoadRewardedAd()
    {
        if (!IsInitialized || _rewardedAd == null) return;
        if (_rewardedAd.IsAdReady()) return;

        _rewardedAd.LoadAd();
    }

    /// <summary>
    /// Shows the rewarded ad if ready; returns true if display was triggered.
    /// </summary>
    public bool ShowRewardedAd()
    {
        if (IsRewardedAdReady)
        {
            _rewardedAd.ShowAd();
            return true;
        }

        if (EnableTestMode && SimulateRewardWhenUnavailableInTestMode)
        {
            Log("Test Mode fallback: Showing simulated rewarded ad overlay.");
            GetOrCreateTestOverlay().ShowRewarded(
                RewardGemAmount,
                HandleTestRewardedCompleted,
                HandleTestRewardedCancelled);
            return true;
        }

        LogWarning(RewardedNotReadyMessage);
        OnRewardedAdFailed?.Invoke(RewardedNotReadyMessage);
        LoadRewardedAd();
        return false;
    }
    #endregion

    #region Private Methods
    private string GetPlatformAppKey()
    {
#if UNITY_IOS
        return IosAppKey;
#else
        return AndroidAppKey;
#endif
    }

    private string GetPlatformBannerAdUnitId()
    {
#if UNITY_IOS
        return IosBannerAdUnitId;
#else
        return AndroidBannerAdUnitId;
#endif
    }

    private string GetPlatformRewardedAdUnitId()
    {
#if UNITY_IOS
        return IosRewardedAdUnitId;
#else
        return AndroidRewardedAdUnitId;
#endif
    }

    private void HandleInitSuccess(LevelPlayConfiguration config)
    {
        _isInitializing = false;
        IsInitialized = true;
        UnsubscribeSdkEvents();
        Log("LevelPlay SDK initialized successfully.");

        SetupBannerAd();
        SetupRewardedAd();
    }

    private void HandleInitFailed(LevelPlayInitError error)
    {
        _isInitializing = false;
        IsInitialized = false;
        UnsubscribeSdkEvents();
        LogWarning($"LevelPlay initialization failed: {error.ErrorMessage}");
    }

    private void UnsubscribeSdkEvents()
    {
        LevelPlay.OnInitSuccess -= HandleInitSuccess;
        LevelPlay.OnInitFailed -= HandleInitFailed;
    }

    private void SetupBannerAd()
    {
        string bannerAdUnitId = GetPlatformBannerAdUnitId();
        if (string.IsNullOrWhiteSpace(bannerAdUnitId))
        {
            LogWarning(MissingBannerIdWarning);
            return;
        }

        var configBuilder = new LevelPlayBannerAd.Config.Builder();
        configBuilder.SetSize(LevelPlayAdSize.BANNER);
        configBuilder.SetPosition(LevelPlayBannerPosition.BottomCenter);
        configBuilder.SetDisplayOnLoad(false);
        configBuilder.SetRespectSafeArea(true);

        _bannerAd = new LevelPlayBannerAd(bannerAdUnitId, configBuilder.Build());
        _bannerAd.OnAdLoaded += HandleBannerLoaded;
        _bannerAd.OnAdLoadFailed += HandleBannerLoadFailed;
        _bannerAd.OnAdDisplayFailed += HandleBannerDisplayFailed;

        _bannerAd.LoadAd();
    }

    private void SetupRewardedAd()
    {
        string rewardedAdUnitId = GetPlatformRewardedAdUnitId();
        if (string.IsNullOrWhiteSpace(rewardedAdUnitId))
        {
            LogWarning(MissingRewardedIdWarning);
            return;
        }

        _rewardedAd = new LevelPlayRewardedAd(rewardedAdUnitId);
        _rewardedAd.OnAdLoaded += HandleRewardedLoaded;
        _rewardedAd.OnAdLoadFailed += HandleRewardedLoadFailed;
        _rewardedAd.OnAdDisplayFailed += HandleRewardedDisplayFailed;
        _rewardedAd.OnAdRewarded += HandleRewardedEarned;
        _rewardedAd.OnAdClosed += HandleRewardedClosed;

        _rewardedAd.LoadAd();
    }

    private void CleanupBannerAd()
    {
        if (_bannerAd == null) return;

        _bannerAd.OnAdLoaded -= HandleBannerLoaded;
        _bannerAd.OnAdLoadFailed -= HandleBannerLoadFailed;
        _bannerAd.OnAdDisplayFailed -= HandleBannerDisplayFailed;
        _bannerAd.DestroyAd();
        _bannerAd = null;
        _isBannerLoaded = false;
    }

    private void CleanupRewardedAd()
    {
        if (_rewardedAd == null) return;

        _rewardedAd.OnAdLoaded -= HandleRewardedLoaded;
        _rewardedAd.OnAdLoadFailed -= HandleRewardedLoadFailed;
        _rewardedAd.OnAdDisplayFailed -= HandleRewardedDisplayFailed;
        _rewardedAd.OnAdRewarded -= HandleRewardedEarned;
        _rewardedAd.OnAdClosed -= HandleRewardedClosed;
        _rewardedAd.DestroyAd();
        _rewardedAd = null;
    }

    private void HandleBannerLoaded(LevelPlayAdInfo adInfo)
    {
        _isBannerLoaded = true;
        Log("Banner ad loaded.");

        if (_shouldShowBanner)
        {
            _testOverlay?.SetBannerVisible(false);
            _bannerAd?.ShowAd();
        }
        else
        {
            _bannerAd?.HideAd();
        }
    }

    private void HandleBannerLoadFailed(LevelPlayAdError error)
    {
        _isBannerLoaded = false;
        LogWarning($"Banner ad load failed: {error.ErrorMessage}");
        Invoke(nameof(RetryLoadBanner), AdRetryDelaySeconds);
    }

    private void HandleBannerDisplayFailed(LevelPlayAdInfo adInfo, LevelPlayAdError error)
    {
        LogWarning($"Banner ad display failed: {error.ErrorMessage}");
        Invoke(nameof(RetryLoadBanner), AdRetryDelaySeconds);
    }

    private void RetryLoadBanner()
    {
        _bannerAd?.LoadAd();
    }

    private void HandleRewardedLoaded(LevelPlayAdInfo adInfo)
    {
        Log("Rewarded ad loaded.");
        OnRewardedAdAvailabilityChanged?.Invoke(true);
    }

    private void HandleRewardedLoadFailed(LevelPlayAdError error)
    {
        LogWarning($"Rewarded ad load failed: {error.ErrorMessage}");
        OnRewardedAdAvailabilityChanged?.Invoke(false);
        Invoke(nameof(LoadRewardedAd), AdRetryDelaySeconds);
    }

    private void HandleRewardedDisplayFailed(LevelPlayAdInfo adInfo, LevelPlayAdError error)
    {
        LogWarning($"Rewarded ad display failed: {error.ErrorMessage}");
        OnRewardedAdAvailabilityChanged?.Invoke(false);
        OnRewardedAdFailed?.Invoke(error.ErrorMessage);
        LoadRewardedAd();
    }

    private void HandleRewardedEarned(LevelPlayAdInfo adInfo, LevelPlayReward reward)
    {
        PlayerSaveDataController.Instance.AddGem(RewardGemAmount);
        Log($"Rewarded ad completed. Granted {RewardGemAmount} Gems.");
        OnRewardedAdCompleted?.Invoke(RewardGemAmount);
    }

    private void HandleRewardedClosed(LevelPlayAdInfo adInfo)
    {
        Log("Rewarded ad closed.");
        OnRewardedAdAvailabilityChanged?.Invoke(false);
        LoadRewardedAd();
    }

    private TestAdOverlay GetOrCreateTestOverlay()
    {
        if (_testOverlay != null) return _testOverlay;

        GameObject overlayObject = new GameObject(nameof(TestAdOverlay));
        overlayObject.transform.SetParent(transform, false);
        _testOverlay = overlayObject.AddComponent<TestAdOverlay>();
        return _testOverlay;
    }

    private void HandleTestRewardedCompleted()
    {
        PlayerSaveDataController.Instance.AddGem(RewardGemAmount);
        Log($"Test rewarded ad completed. Granted {RewardGemAmount} Gems.");
        OnRewardedAdCompleted?.Invoke(RewardGemAmount);
        LoadRewardedAd();
    }

    private void HandleTestRewardedCancelled(string reason)
    {
        LogWarning(reason);
        OnRewardedAdFailed?.Invoke(reason);
        LoadRewardedAd();
    }

    private void Log(string message)
    {
        if (!EnableDebugLogs) return;
        Debug.Log($"{LogPrefix} {message}");
    }

    private void LogWarning(string message)
    {
        if (!EnableDebugLogs) return;
        Debug.LogWarning($"{LogPrefix} {message}");
    }
    #endregion
}
