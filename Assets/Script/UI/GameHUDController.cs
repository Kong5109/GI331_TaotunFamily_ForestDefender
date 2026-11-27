using TMPro;
using UnityEngine;
using UIImage = UnityEngine.UI.Image;

/// <summary>
/// Controls the in-game player HUD displaying gold, gold per second, survival timer, and core tower HP.
/// </summary>
public class GameHUDController : MonoBehaviour
{
    #region Variables & Properties
    [field: Header("System References")]
    [field: SerializeField] public GameSession Session { get; private set; }
    [field: SerializeField] public EnemySpawner Spawner { get; private set; }
    [field: SerializeField] public CoreTower Core { get; private set; }

    [field: Header("Economy UI")]
    [field: SerializeField] public TMP_Text GoldText { get; private set; }
    [field: SerializeField] public TMP_Text GoldPerSecText { get; private set; }

    [field: Header("Survival Timer UI")]
    [field: SerializeField] public UIImage TimerFillImage { get; private set; }
    [field: SerializeField] public TMP_Text TimerText { get; private set; }

    [field: Header("Core Tower HP UI")]
    [field: SerializeField] public UIImage CoreHpFillImage { get; private set; }
    [field: SerializeField] public TMP_Text CoreHpText { get; private set; }

    private const float ZeroValue = 0f;
    private const float FullFillAmount = 1f;
    private const int SecondsPerMinute = 60;
    private const int UninitializedSeconds = -1;
    private const string GoldFormat = "{0}";
    private const string GoldPerSecFormat = "+{0}/s";
    private const string TimerFormat = "{0:00}:{1:00}";
    private const string CoreHpFormat = "{0}/{1}";

    private int _lastDisplayedSeconds = UninitializedSeconds;
    #endregion

    #region Unity Lifecycle Methods
    private void OnEnable()
    {
        if (Session == null)
        {
            Session = GameSession.Instance;
        }

        if (Session != null)
        {
            Session.OnGoldChanged += HandleGoldChanged;
            Session.OnBuffStatsChanged += HandleBuffStatsChanged;
        }

        if (Spawner != null)
        {
            Spawner.OnSurvivalTimeUpdated += HandleSurvivalTimeUpdated;
        }

        if (Core != null)
        {
            Core.OnHPChanged += HandleCoreHpChanged;
        }
    }

    private void Start()
    {
        if (Session == null)
        {
            Session = GameSession.Instance;
            if (Session != null)
            {
                Session.OnGoldChanged += HandleGoldChanged;
                Session.OnBuffStatsChanged += HandleBuffStatsChanged;
            }
        }

        SyncInitialState();
    }

    private void OnDisable()
    {
        if (Session != null)
        {
            Session.OnGoldChanged -= HandleGoldChanged;
            Session.OnBuffStatsChanged -= HandleBuffStatsChanged;
        }

        if (Spawner != null)
        {
            Spawner.OnSurvivalTimeUpdated -= HandleSurvivalTimeUpdated;
        }

        if (Core != null)
        {
            Core.OnHPChanged -= HandleCoreHpChanged;
        }
    }
    #endregion

    #region Public Methods
    public void SyncInitialState()
    {
        if (Session != null)
        {
            HandleGoldChanged(Session.CurrentGold);
            HandleBuffStatsChanged();
        }

        if (Spawner != null)
        {
            HandleSurvivalTimeUpdated(Spawner.SurvivalTime, Spawner.MaxSurvivalTime);
        }

        if (Core != null)
        {
            HandleCoreHpChanged(Core.CurrentHP, Core.MaxHP);
        }
    }
    #endregion

    #region Private Methods
    private void HandleGoldChanged(int currentGold)
    {
        if (GoldText != null)
        {
            GoldText.SetText(GoldFormat, currentGold);
        }
    }

    private void HandleBuffStatsChanged()
    {
        if (GoldPerSecText != null && Session != null)
        {
            GoldPerSecText.SetText(GoldPerSecFormat, Session.TotalGoldPerSec);
        }
    }

    private void HandleSurvivalTimeUpdated(float elapsedTime, float maxSurvivalTime)
    {
        float remaining = Mathf.Max(ZeroValue, maxSurvivalTime - elapsedTime);

        if (TimerFillImage != null)
        {
            TimerFillImage.fillAmount = maxSurvivalTime > ZeroValue
                ? Mathf.Clamp01(remaining / maxSurvivalTime)
                : ZeroValue;
        }

        int totalSeconds = Mathf.CeilToInt(remaining);
        if (TimerText != null && totalSeconds != _lastDisplayedSeconds)
        {
            _lastDisplayedSeconds = totalSeconds;
            int minutes = totalSeconds / SecondsPerMinute;
            int seconds = totalSeconds % SecondsPerMinute;
            TimerText.SetText(TimerFormat, minutes, seconds);
        }
    }

    private void HandleCoreHpChanged(int currentHp, int maxHp)
    {
        if (CoreHpFillImage != null)
        {
            CoreHpFillImage.fillAmount = maxHp > 0
                ? Mathf.Clamp01((float)currentHp / maxHp)
                : FullFillAmount;
        }

        if (CoreHpText != null)
        {
            CoreHpText.SetText(CoreHpFormat, currentHp, maxHp);
        }
    }
    #endregion
}
