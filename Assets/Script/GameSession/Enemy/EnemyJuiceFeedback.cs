using UnityEngine;

/// <summary>
/// Plays a subtle squash-and-stretch pop animation when the attached Enemy takes damage.
/// </summary>
public class EnemyJuiceFeedback : MonoBehaviour
{
    #region Variables & Properties
    [field: SerializeField] public Enemy TargetEnemy { get; private set; }
    [field: SerializeField] public float Duration { get; private set; } = DefaultDuration;
    [field: SerializeField] public Vector2 HitSquashScale { get; private set; } = new Vector2(1.14f, 0.86f);

    private const float DefaultDuration = 0.10f;
    private const float UninitializedValue = -1f;
    private const float MinValidValue = 0f;
    private const float ZeroTime = 0f;
    private const float FullProgress = 1f;

    private Vector3 _baseScale = Vector3.one;
    private float _lastHp = UninitializedValue;
    private float _lastArmor = UninitializedValue;
    private float _elapsed;
    private bool _isAnimating;
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        if (TargetEnemy == null)
        {
            TargetEnemy = GetComponent<Enemy>();
        }

        _baseScale = transform.localScale;
    }

    private void OnEnable()
    {
        _lastHp = UninitializedValue;
        _lastArmor = UninitializedValue;
        _isAnimating = false;
        transform.localScale = _baseScale;

        if (TargetEnemy != null)
        {
            TargetEnemy.OnHealthChanged += HandleHealthChanged;
            TargetEnemy.OnArmorChanged += HandleArmorChanged;
        }
    }

    private void Update()
    {
        if (!_isAnimating) return;

        _elapsed += Time.deltaTime;
        float progress = Duration > ZeroTime ? Mathf.Clamp01(_elapsed / Duration) : FullProgress;
        Vector3 targetSquash = new Vector3(_baseScale.x * HitSquashScale.x, _baseScale.y * HitSquashScale.y, _baseScale.z);
        transform.localScale = Vector3.Lerp(targetSquash, _baseScale, progress);

        if (progress >= FullProgress)
        {
            transform.localScale = _baseScale;
            _isAnimating = false;
        }
    }

    private void OnDisable()
    {
        if (TargetEnemy != null)
        {
            TargetEnemy.OnHealthChanged -= HandleHealthChanged;
            TargetEnemy.OnArmorChanged -= HandleArmorChanged;
        }

        _isAnimating = false;
        transform.localScale = _baseScale;
    }
    #endregion

    #region Private Methods
    private void HandleHealthChanged(float currentHp, float maxHp)
    {
        if (_lastHp >= MinValidValue && currentHp < _lastHp)
        {
            TriggerSquash();
        }

        _lastHp = currentHp;
    }

    private void HandleArmorChanged(float currentArmor, float maxArmor)
    {
        if (_lastArmor >= MinValidValue && currentArmor < _lastArmor)
        {
            TriggerSquash();
        }

        _lastArmor = currentArmor;
    }

    private void TriggerSquash()
    {
        _elapsed = ZeroTime;
        _isAnimating = true;
        transform.localScale = new Vector3(_baseScale.x * HitSquashScale.x, _baseScale.y * HitSquashScale.y, _baseScale.z);
    }
    #endregion
}
