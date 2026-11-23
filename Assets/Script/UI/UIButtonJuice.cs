using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Provides tactile press-shrink, release-bounce, click ripple VFX, and optional idle pulse/shine
/// for uGUI buttons with zero per-frame GC allocations.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public class UIButtonJuice : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IPointerClickHandler
{
    #region Variables & Properties
    [field: Header("Scale Juice Settings")]
    [field: SerializeField] public float PressedScale { get; private set; } = 0.90f;
    [field: SerializeField] public float ReleaseOvershootScale { get; private set; } = 1.05f;
    [field: SerializeField] public float PressLerpSpeed { get; private set; } = 22f;
    [field: SerializeField] public float ReleaseLerpSpeed { get; private set; } = 16f;

    [field: Header("Click Ripple VFX (Optional)")]
    [field: SerializeField] public UnityEngine.UI.Image RippleGraphic { get; private set; }
    [field: SerializeField] public float RippleDuration { get; private set; } = 0.28f;
    [field: SerializeField] public float RippleStartScale { get; private set; } = 1.0f;
    [field: SerializeField] public float RippleEndScale { get; private set; } = 1.32f;
    [field: SerializeField] public float RippleStartAlpha { get; private set; } = 0.65f;

    [field: Header("Idle CTA VFX (Optional)")]
    [field: SerializeField] public bool EnableIdlePulse { get; private set; } = false;
    [field: SerializeField] public float IdlePulseAmplitude { get; private set; } = 0.025f;
    [field: SerializeField] public float IdlePulseSpeed { get; private set; } = 2.4f;
    [field: SerializeField] public RectTransform ShineGraphic { get; private set; }
    [field: SerializeField] public float ShineDuration { get; private set; } = 0.65f;
    [field: SerializeField] public float ShineInterval { get; private set; } = 2.8f;

    public bool IsPressed { get; private set; }

    private const float ZeroValue = 0f;
    private const float OneValue = 1f;
    private const float HalfValue = 0.5f;
    private const float ScaleSnapEpsilon = 0.001f;
    private const float OvershootReachEpsilon = 0.015f;
    private const float ShinePaddingMultiplier = 1.35f;

    private RectTransform _rectTransform;
    private UnityEngine.UI.Button _button;
    private Vector3 _baseScale = Vector3.one;
    private float _currentScaleMultiplier = OneValue;
    private float _targetScaleMultiplier = OneValue;
    private bool _isOvershooting;

    private bool _isRippleActive;
    private float _rippleElapsed;
    private Color _rippleBaseColor = Color.white;

    private float _idlePulsePhase;
    private float _shineTimer;
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
        _button = GetComponent<UnityEngine.UI.Button>();
        _baseScale = _rectTransform.localScale;

        if (RippleGraphic != null)
        {
            _rippleBaseColor = RippleGraphic.color;
            HideRipple();
        }
    }

    private void OnEnable()
    {
        ResetVisualState();
        enabled = HasContinuousEffects();
    }

    private void Update()
    {
        float deltaTime = Time.unscaledDeltaTime;
        if (deltaTime <= ZeroValue) return;

        bool keepRunning = false;

        if (UpdateScaleAnimation(deltaTime))
        {
            keepRunning = true;
        }

        if (UpdateRippleEffect(deltaTime))
        {
            keepRunning = true;
        }

        if (UpdateShineEffect(deltaTime))
        {
            keepRunning = true;
        }

        if (EnableIdlePulse)
        {
            keepRunning = true;
        }

        if (!keepRunning)
        {
            enabled = false;
        }
    }

    private void OnDisable()
    {
        ResetVisualState();
    }
    #endregion

    #region Public Methods
    public void OnPointerDown(PointerEventData eventData)
    {
        if (!IsInteractable()) return;

        IsPressed = true;
        _isOvershooting = false;
        _targetScaleMultiplier = PressedScale;
        enabled = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!IsPressed) return;

        IsPressed = false;
        _isOvershooting = true;
        _targetScaleMultiplier = ReleaseOvershootScale;
        enabled = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!IsPressed) return;

        IsPressed = false;
        _isOvershooting = false;
        _targetScaleMultiplier = OneValue;
        enabled = true;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!IsInteractable()) return;

        PlayClickRipple();
    }

    /// <summary>
    /// Restores the button scale and VFX elements to their default resting state.
    /// </summary>
    public void ResetVisualState()
    {
        IsPressed = false;
        _isOvershooting = false;
        _currentScaleMultiplier = OneValue;
        _targetScaleMultiplier = OneValue;
        _idlePulsePhase = ZeroValue;
        _shineTimer = ZeroValue;

        if (_rectTransform != null)
        {
            _rectTransform.localScale = _baseScale;
        }

        HideRipple();
        ResetShinePosition();
    }
    #endregion

    #region Private Methods
    private bool IsInteractable()
    {
        return _button == null || _button.interactable;
    }

    private bool HasContinuousEffects()
    {
        return EnableIdlePulse || ShineGraphic != null;
    }

    private void PlayClickRipple()
    {
        if (RippleGraphic == null || RippleDuration <= ZeroValue) return;

        _isRippleActive = true;
        _rippleElapsed = ZeroValue;
        RippleGraphic.gameObject.SetActive(true);
        RippleGraphic.rectTransform.localScale = Vector3.one * RippleStartScale;

        Color startColor = _rippleBaseColor;
        startColor.a = RippleStartAlpha;
        RippleGraphic.color = startColor;

        enabled = true;
    }

    private bool UpdateScaleAnimation(float deltaTime)
    {
        float lerpSpeed = IsPressed ? PressLerpSpeed : ReleaseLerpSpeed;
        float t = OneValue - Mathf.Exp(-lerpSpeed * deltaTime);
        _currentScaleMultiplier = Mathf.Lerp(_currentScaleMultiplier, _targetScaleMultiplier, t);

        if (_isOvershooting && Mathf.Abs(_currentScaleMultiplier - ReleaseOvershootScale) <= OvershootReachEpsilon)
        {
            _isOvershooting = false;
            _targetScaleMultiplier = OneValue;
        }

        bool isSettling = Mathf.Abs(_currentScaleMultiplier - _targetScaleMultiplier) > ScaleSnapEpsilon || _isOvershooting;
        if (!isSettling)
        {
            _currentScaleMultiplier = _targetScaleMultiplier;
        }

        float idleOffset = ZeroValue;
        if (EnableIdlePulse && !IsPressed && !isSettling)
        {
            _idlePulsePhase += deltaTime * IdlePulseSpeed;
            idleOffset = Mathf.Sin(_idlePulsePhase) * IdlePulseAmplitude;
        }

        _rectTransform.localScale = _baseScale * (_currentScaleMultiplier + idleOffset);
        return isSettling || IsPressed;
    }

    private bool UpdateRippleEffect(float deltaTime)
    {
        if (!_isRippleActive || RippleGraphic == null) return false;

        _rippleElapsed += deltaTime;
        float progress = Mathf.Clamp01(_rippleElapsed / RippleDuration);
        float easedProgress = OneValue - ((OneValue - progress) * (OneValue - progress));

        float scale = Mathf.Lerp(RippleStartScale, RippleEndScale, easedProgress);
        RippleGraphic.rectTransform.localScale = Vector3.one * scale;

        Color color = _rippleBaseColor;
        color.a = Mathf.Lerp(RippleStartAlpha, ZeroValue, easedProgress);
        RippleGraphic.color = color;

        if (progress >= OneValue)
        {
            HideRipple();
            return false;
        }

        return true;
    }

    private bool UpdateShineEffect(float deltaTime)
    {
        if (ShineGraphic == null || ShineDuration <= ZeroValue) return false;

        float totalCycle = ShineDuration + ShineInterval;
        if (totalCycle <= ZeroValue) return false;

        _shineTimer = (_shineTimer + deltaTime) % totalCycle;

        float travelHalfWidth = _rectTransform.rect.width * HalfValue * ShinePaddingMultiplier;
        if (_shineTimer <= ShineDuration)
        {
            float progress = _shineTimer / ShineDuration;
            float xPos = Mathf.Lerp(-travelHalfWidth, travelHalfWidth, progress);
            Vector2 anchoredPos = ShineGraphic.anchoredPosition;
            anchoredPos.x = xPos;
            ShineGraphic.anchoredPosition = anchoredPos;
        }
        else
        {
            Vector2 anchoredPos = ShineGraphic.anchoredPosition;
            anchoredPos.x = -travelHalfWidth;
            ShineGraphic.anchoredPosition = anchoredPos;
        }

        return true;
    }

    private void HideRipple()
    {
        _isRippleActive = false;
        _rippleElapsed = ZeroValue;

        if (RippleGraphic == null) return;

        Color transparentColor = _rippleBaseColor;
        transparentColor.a = ZeroValue;
        RippleGraphic.color = transparentColor;
        RippleGraphic.rectTransform.localScale = Vector3.one * RippleStartScale;
        RippleGraphic.gameObject.SetActive(false);
    }

    private void ResetShinePosition()
    {
        if (ShineGraphic == null || _rectTransform == null) return;

        float travelHalfWidth = _rectTransform.rect.width * HalfValue * ShinePaddingMultiplier;
        Vector2 anchoredPos = ShineGraphic.anchoredPosition;
        anchoredPos.x = -travelHalfWidth;
        ShineGraphic.anchoredPosition = anchoredPos;
    }
    #endregion
}
