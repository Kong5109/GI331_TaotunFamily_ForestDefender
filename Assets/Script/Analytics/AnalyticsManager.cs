using System;
using System.Threading.Tasks;
using Unity.Services.Analytics;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Centralized Unity Analytics manager that initializes Unity Services, starts data collection,
/// and observes gameplay and economy events to send Custom Events to the Unity Analytics server.
/// </summary>
public class AnalyticsManager : MonoBehaviour
{
    #region Variables & Properties
    public static AnalyticsManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindAnyObjectByType<AnalyticsManager>();
                if (instance == null)
                {
                    GameObject managerObject = new GameObject(nameof(AnalyticsManager));
                    instance = managerObject.AddComponent<AnalyticsManager>();
                }
            }
            return instance;
        }
    }

    public static bool HasInstance => instance != null;

    [field: Header("Analytics Settings")]
    [field: SerializeField] public bool EnableDebugLogs { get; private set; } = true;
    [field: SerializeField] public bool FlushOnCriticalEvents { get; private set; } = true;

    public bool IsInitialized { get; private set; }

    private const string LogPrefix = "[Analytics]";
    private const string UnknownId = "unknown";
    private const int ZeroInt = 0;
    private const float ZeroFloat = 0f;

    // Custom Event names (must match Unity Cloud Dashboard Event Manager schemas)
    private const string EventRunEnded = "run_ended";
    private const string EventTowerPlaced = "tower_placed";
    private const string EventBuffPurchased = "buff_purchased";
    private const string EventTowerMetaUpgraded = "tower_meta_upgraded";
    private const string EventIapPurchased = "iap_purchased";

    // Custom Event parameter keys
    private const string ParamIsVictory = "is_victory";
    private const string ParamDurationSec = "duration_sec";
    private const string ParamGoldPerSec = "gold_per_sec";
    private const string ParamCoreHpRemaining = "core_hp_remaining";
    private const string ParamTowerId = "tower_id";
    private const string ParamTowerLevel = "tower_level";
    private const string ParamGoldCost = "gold_cost";
    private const string ParamBuffId = "buff_id";
    private const string ParamBuffCost = "buff_cost";
    private const string ParamNewLevel = "new_level";
    private const string ParamGemSpent = "gem_spent";
    private const string ParamProductId = "product_id";

    private static AnalyticsManager instance;

    private PlayerSaveDataController _boundSaveController;
    private IAPManager _boundIAPManager;
    private GameSession _boundGameSession;
    private TowerPlacement _boundTowerPlacement;
    private BuffShopUI _boundBuffShop;
    private float _runStartRealtime;
    private bool _isInitializing;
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

        _ = InitializeAnalyticsAsync();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
        BindAllAvailableSources();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        UnbindAllSources();
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }
    #endregion

    #region Public Methods
    /// <summary>
    /// Forces an immediate upload of all buffered Analytics events to the Unity server.
    /// </summary>
    public void FlushEvents()
    {
        if (!IsInitialized)
        {
            LogWarning("Cannot flush events before Analytics is initialized.");
            return;
        }

        try
        {
            AnalyticsService.Instance.Flush();
            LogInfo("Flushed queued events to Unity Analytics server.");
        }
        catch (Exception ex)
        {
            LogWarning($"Flush failed: {ex.Message}");
        }
    }
    #endregion

    #region Private Methods
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoBootstrap()
    {
        _ = Instance;
    }

    private async Task InitializeAnalyticsAsync()
    {
        if (IsInitialized || _isInitializing) return;

        _isInitializing = true;

        try
        {
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
            {
                await UnityServices.InitializeAsync();
            }

            AnalyticsService.Instance.StartDataCollection();
            IsInitialized = true;

            LogInfo($"Unity Services initialized. Data collection started (SessionID: {AnalyticsService.Instance.SessionID}).");
        }
        catch (Exception ex)
        {
            LogWarning($"Initialization failed (offline or unlinked project?): {ex.Message}");
        }
        finally
        {
            _isInitializing = false;
        }
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        BindAllAvailableSources();
    }

    private void BindAllAvailableSources()
    {
        BindPersistentManagers();
        BindSceneManagers();
    }

    private void BindPersistentManagers()
    {
        if (_boundSaveController == null && PlayerSaveDataController.HasInstance)
        {
            _boundSaveController = PlayerSaveDataController.Instance;
            _boundSaveController.OnTowerUpgraded += HandleTowerMetaUpgraded;
        }

        if (_boundIAPManager == null && IAPManager.HasInstance)
        {
            _boundIAPManager = IAPManager.Instance;
            _boundIAPManager.OnProductPurchased += HandleIapPurchased;
        }
    }

    private void BindSceneManagers()
    {
        GameSession currentSession = GameSession.Instance != null
            ? GameSession.Instance
            : FindAnyObjectByType<GameSession>(FindObjectsInactive.Include);

        if (_boundGameSession != currentSession)
        {
            UnbindGameSession();
            _boundGameSession = currentSession;
            if (_boundGameSession != null)
            {
                _boundGameSession.OnGameVictory += HandleGameVictory;
                _boundGameSession.OnGameDefeat += HandleGameDefeat;
                _runStartRealtime = Time.realtimeSinceStartup;
            }
        }

        TowerPlacement currentPlacement = FindAnyObjectByType<TowerPlacement>(FindObjectsInactive.Include);
        if (_boundTowerPlacement != currentPlacement)
        {
            UnbindTowerPlacement();
            _boundTowerPlacement = currentPlacement;
            if (_boundTowerPlacement != null)
            {
                _boundTowerPlacement.OnTowerPlaced += HandleTowerPlaced;
            }
        }

        BuffShopUI currentBuffShop = FindAnyObjectByType<BuffShopUI>(FindObjectsInactive.Include);
        if (_boundBuffShop != currentBuffShop)
        {
            UnbindBuffShop();
            _boundBuffShop = currentBuffShop;
            if (_boundBuffShop != null)
            {
                _boundBuffShop.OnBuffPurchased += HandleBuffPurchased;
            }
        }
    }

    private void UnbindAllSources()
    {
        if (_boundSaveController != null)
        {
            _boundSaveController.OnTowerUpgraded -= HandleTowerMetaUpgraded;
            _boundSaveController = null;
        }

        if (_boundIAPManager != null)
        {
            _boundIAPManager.OnProductPurchased -= HandleIapPurchased;
            _boundIAPManager = null;
        }

        UnbindGameSession();
        UnbindTowerPlacement();
        UnbindBuffShop();
    }

    private void UnbindGameSession()
    {
        if (_boundGameSession == null) return;

        _boundGameSession.OnGameVictory -= HandleGameVictory;
        _boundGameSession.OnGameDefeat -= HandleGameDefeat;
        _boundGameSession = null;
    }

    private void UnbindTowerPlacement()
    {
        if (_boundTowerPlacement == null) return;

        _boundTowerPlacement.OnTowerPlaced -= HandleTowerPlaced;
        _boundTowerPlacement = null;
    }

    private void UnbindBuffShop()
    {
        if (_boundBuffShop == null) return;

        _boundBuffShop.OnBuffPurchased -= HandleBuffPurchased;
        _boundBuffShop = null;
    }

    private void HandleGameVictory()
    {
        RecordRunEnded(true);
    }

    private void HandleGameDefeat()
    {
        RecordRunEnded(false);
    }

    private void RecordRunEnded(bool isVictory)
    {
        float durationSec = _runStartRealtime > ZeroFloat
            ? Mathf.Max(ZeroFloat, Time.realtimeSinceStartup - _runStartRealtime)
            : ZeroFloat;
        int goldPerSec = _boundGameSession != null ? _boundGameSession.TotalGoldPerSec : ZeroInt;
        int coreHpRemaining = _boundGameSession != null && _boundGameSession.Core != null
            ? _boundGameSession.Core.CurrentHP
            : ZeroInt;

        CustomEvent runEndedEvent = new(EventRunEnded)
        {
            { ParamIsVictory, isVictory },
            { ParamDurationSec, durationSec },
            { ParamGoldPerSec, goldPerSec },
            { ParamCoreHpRemaining, coreHpRemaining }
        };

        string summary = $"{ParamIsVictory}={isVictory}, {ParamDurationSec}={durationSec:F1}, {ParamGoldPerSec}={goldPerSec}, {ParamCoreHpRemaining}={coreHpRemaining}";
        RecordCustomEvent(runEndedEvent, EventRunEnded, summary, FlushOnCriticalEvents);
    }

    private void HandleTowerPlaced(TowerSO towerData, int towerLevel)
    {
        if (towerData == null) return;

        string towerId = !string.IsNullOrEmpty(towerData.TowerName) ? towerData.TowerName : towerData.name;
        CustomEvent towerPlacedEvent = new(EventTowerPlaced)
        {
            { ParamTowerId, towerId },
            { ParamTowerLevel, towerLevel },
            { ParamGoldCost, towerData.Cost }
        };

        string summary = $"{ParamTowerId}={towerId}, {ParamTowerLevel}={towerLevel}, {ParamGoldCost}={towerData.Cost}";
        RecordCustomEvent(towerPlacedEvent, EventTowerPlaced, summary, false);
    }

    private void HandleBuffPurchased(BuffSO buffData)
    {
        if (buffData == null) return;

        string buffId = !string.IsNullOrEmpty(buffData.Name) ? buffData.Name : buffData.name;
        int goldPerSec = _boundGameSession != null ? _boundGameSession.TotalGoldPerSec : ZeroInt;

        CustomEvent buffPurchasedEvent = new(EventBuffPurchased)
        {
            { ParamBuffId, buffId },
            { ParamBuffCost, buffData.Cost },
            { ParamGoldPerSec, goldPerSec }
        };

        string summary = $"{ParamBuffId}={buffId}, {ParamBuffCost}={buffData.Cost}, {ParamGoldPerSec}={goldPerSec}";
        RecordCustomEvent(buffPurchasedEvent, EventBuffPurchased, summary, false);
    }

    private void HandleTowerMetaUpgraded(string towerId, int newLevel, int gemSpent)
    {
        string safeTowerId = !string.IsNullOrEmpty(towerId) ? towerId : UnknownId;
        CustomEvent upgradeEvent = new(EventTowerMetaUpgraded)
        {
            { ParamTowerId, safeTowerId },
            { ParamNewLevel, newLevel },
            { ParamGemSpent, gemSpent }
        };

        string summary = $"{ParamTowerId}={safeTowerId}, {ParamNewLevel}={newLevel}, {ParamGemSpent}={gemSpent}";
        RecordCustomEvent(upgradeEvent, EventTowerMetaUpgraded, summary, FlushOnCriticalEvents);
    }

    private void HandleIapPurchased(string productId)
    {
        string safeProductId = !string.IsNullOrEmpty(productId) ? productId : UnknownId;
        CustomEvent iapEvent = new(EventIapPurchased)
        {
            { ParamProductId, safeProductId }
        };

        string summary = $"{ParamProductId}={safeProductId}";
        RecordCustomEvent(iapEvent, EventIapPurchased, summary, FlushOnCriticalEvents);
    }

    private void RecordCustomEvent(CustomEvent customEvent, string eventName, string summary, bool shouldFlush)
    {
        if (!IsInitialized)
        {
            LogWarning($"Skipped '{eventName}' ({summary}) because Analytics is not initialized.");
            return;
        }

        try
        {
            AnalyticsService.Instance.RecordEvent(customEvent);
            LogInfo($"Recorded '{eventName}' -> {summary}");

            if (shouldFlush)
            {
                AnalyticsService.Instance.Flush();
                LogInfo($"Flushed '{eventName}' to Unity Analytics server.");
            }
        }
        catch (Exception ex)
        {
            LogWarning($"Failed to record '{eventName}': {ex.Message}");
        }
    }

    private void LogInfo(string message)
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
