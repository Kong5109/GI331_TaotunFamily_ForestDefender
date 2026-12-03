using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Toggles gameplay speed between 1x and 2x via a HUD button next to the Shop button.
/// </summary>
public class GameSpeedToggleUI : MonoBehaviour
{
    #region Variables & Properties
    [field: Header("UI References")]
    [field: SerializeField] public Button TargetButton { get; private set; }
    [field: SerializeField] public Image ButtonBackground { get; private set; }
    [field: SerializeField] public TextMeshProUGUI LabelText { get; private set; }

    [field: Header("Visual Settings")]
    [field: SerializeField] public Color NormalColor { get; private set; } = new Color(0.22f, 0.25f, 0.30f, 0.95f);
    [field: SerializeField] public Color FastColor { get; private set; } = new Color(0.95f, 0.55f, 0.15f, 1f);

    public bool IsFastSpeed { get; private set; }

    private const float NormalTimeScale = 1f;
    private const float FastTimeScale = 2f;
    private const float PausedTimeScale = 0f;
    private const string NormalLabel = "1x";
    private const string FastLabel = "2x";
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        if (TargetButton == null)
        {
            TargetButton = GetComponent<Button>();
        }

        if (ButtonBackground == null)
        {
            ButtonBackground = GetComponent<Image>();
        }

        if (LabelText == null)
        {
            LabelText = GetComponentInChildren<TextMeshProUGUI>(true);
        }

        IsFastSpeed = false;
        ApplyVisualState();
    }

    private void OnEnable()
    {
        if (TargetButton != null)
        {
            TargetButton.onClick.AddListener(ToggleSpeed);
        }
    }

    private void OnDisable()
    {
        if (TargetButton != null)
        {
            TargetButton.onClick.RemoveListener(ToggleSpeed);
        }
    }

    private void OnDestroy()
    {
        Time.timeScale = NormalTimeScale;
    }
    #endregion

    #region Public Methods
    /// <summary>
    /// Toggles between 1x and 2x speed when gameplay is active and not paused.
    /// </summary>
    public void ToggleSpeed()
    {
        if (Time.timeScale <= PausedTimeScale) return;
        if (GameSession.Instance != null && GameSession.Instance.IsGameEnded) return;

        IsFastSpeed = !IsFastSpeed;
        Time.timeScale = IsFastSpeed ? FastTimeScale : NormalTimeScale;
        ApplyVisualState();
    }
    #endregion

    #region Private Methods
    private void ApplyVisualState()
    {
        if (LabelText != null)
        {
            LabelText.text = IsFastSpeed ? FastLabel : NormalLabel;
        }

        if (ButtonBackground != null)
        {
            ButtonBackground.color = IsFastSpeed ? FastColor : NormalColor;
        }
    }
    #endregion
}
