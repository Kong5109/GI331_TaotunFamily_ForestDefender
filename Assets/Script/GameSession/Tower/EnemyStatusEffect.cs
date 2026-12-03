using UnityEngine;

public enum StatusEffectType
{
    Burn = 0,
    Slow = 1
}

/// <summary>
/// Manages Burn (DoT) and Slow status effects on a pooled Enemy, including sprite tint feedback.
/// </summary>
public class EnemyStatusEffect : MonoBehaviour
{
    #region Variables & Properties
    public bool IsBurning => _burnRemaining > ZeroDuration;
    public bool IsSlowed => _slowRemaining > ZeroDuration;

    private const float ZeroDuration = 0f;
    private const float MinTickInterval = 0.1f;
    private const float DefaultSpeedMultiplier = 1f;
    private const float NoCritMultiplier = 1f;
    private const float BlendFactor = 0.5f;

    private static readonly Color BurnTint = new Color(1f, 0.52f, 0.25f, 1f);
    private static readonly Color SlowTint = new Color(0.50f, 0.85f, 1f, 1f);

    private Enemy _enemy;
    private SpriteRenderer _spriteRenderer;
    private Color _originalColor = Color.white;
    private bool _hasOriginalColor;

    private float _burnRemaining;
    private float _burnTickTimer;
    private float _burnDamagePerTick;
    private float _burnTickInterval;

    private float _slowRemaining;
    private float _slowSpeedMultiplier = DefaultSpeedMultiplier;
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        CacheComponents();
    }

    private void Update()
    {
        if (_enemy == null || _enemy.IsDead)
        {
            ClearAllEffects();
            return;
        }

        bool visualDirty = false;

        if (_burnRemaining > ZeroDuration)
        {
            _burnRemaining -= Time.deltaTime;
            _burnTickTimer -= Time.deltaTime;

            if (_burnTickTimer <= ZeroDuration && _burnDamagePerTick > ZeroDuration)
            {
                _burnTickTimer = _burnTickInterval;
                _enemy.TakeDamage(_burnDamagePerTick, false, NoCritMultiplier);
                if (_enemy.IsDead)
                {
                    ClearAllEffects();
                    return;
                }
            }

            if (_burnRemaining <= ZeroDuration)
            {
                _burnRemaining = ZeroDuration;
                visualDirty = true;
            }
        }

        if (_slowRemaining > ZeroDuration)
        {
            _slowRemaining -= Time.deltaTime;
            if (_slowRemaining <= ZeroDuration)
            {
                _slowRemaining = ZeroDuration;
                _slowSpeedMultiplier = DefaultSpeedMultiplier;
                _enemy.SetSpeedMultiplier(DefaultSpeedMultiplier);
                visualDirty = true;
            }
        }

        if (visualDirty)
        {
            UpdateVisualTint();
        }
    }

    private void OnDisable()
    {
        ClearAllEffects();
    }
    #endregion

    #region Public Methods
    /// <summary>
    /// Applies or refreshes a Burn damage-over-time effect.
    /// </summary>
    public void ApplyBurn(float duration, float damagePerTick, float tickInterval)
    {
        CacheComponents();
        if (_enemy == null || _enemy.IsDead) return;

        bool wasBurning = IsBurning;
        _burnRemaining = Mathf.Max(_burnRemaining, duration);
        _burnDamagePerTick = Mathf.Max(_burnDamagePerTick, damagePerTick);
        _burnTickInterval = Mathf.Max(MinTickInterval, tickInterval);

        if (!wasBurning)
        {
            _burnTickTimer = _burnTickInterval;
        }

        UpdateVisualTint();
    }

    /// <summary>
    /// Applies or refreshes an Ice Slow movement penalty.
    /// </summary>
    public void ApplySlow(float duration, float slowPercent)
    {
        CacheComponents();
        if (_enemy == null || _enemy.IsDead) return;

        _slowRemaining = Mathf.Max(_slowRemaining, duration);
        float targetMultiplier = Mathf.Clamp01(DefaultSpeedMultiplier - slowPercent);
        _slowSpeedMultiplier = Mathf.Min(_slowSpeedMultiplier, targetMultiplier);
        _enemy.SetSpeedMultiplier(_slowSpeedMultiplier);

        UpdateVisualTint();
    }
    #endregion

    #region Private Methods
    private void CacheComponents()
    {
        if (_enemy == null)
        {
            _enemy = GetComponent<Enemy>();
        }

        if (_spriteRenderer == null)
        {
            _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        if (!_hasOriginalColor && _spriteRenderer != null)
        {
            _originalColor = _spriteRenderer.color;
            _hasOriginalColor = true;
        }
    }

    private void ClearAllEffects()
    {
        _burnRemaining = ZeroDuration;
        _burnTickTimer = ZeroDuration;
        _burnDamagePerTick = ZeroDuration;

        _slowRemaining = ZeroDuration;
        _slowSpeedMultiplier = DefaultSpeedMultiplier;

        if (_enemy != null)
        {
            _enemy.SetSpeedMultiplier(DefaultSpeedMultiplier);
        }

        if (_hasOriginalColor && _spriteRenderer != null)
        {
            _spriteRenderer.color = _originalColor;
        }
    }

    private void UpdateVisualTint()
    {
        if (!_hasOriginalColor || _spriteRenderer == null) return;

        if (IsBurning && IsSlowed)
        {
            _spriteRenderer.color = Color.Lerp(BurnTint, SlowTint, BlendFactor);
        }
        else if (IsBurning)
        {
            _spriteRenderer.color = BurnTint;
        }
        else if (IsSlowed)
        {
            _spriteRenderer.color = SlowTint;
        }
        else
        {
            _spriteRenderer.color = _originalColor;
        }
    }
    #endregion
}
