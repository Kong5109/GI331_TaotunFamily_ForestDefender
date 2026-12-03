using UnityEngine;

/// <summary>
/// Sub-script attached to Enemy prefabs to play EnemyHit SFX via SoundManager when taking damage.
/// </summary>
public class EnemyHitSfx : MonoBehaviour
{
    #region Variables & Properties
    [field: SerializeField] public Enemy TargetEnemy { get; private set; }
    [field: SerializeField] public SoundId HitSfxId { get; private set; } = SoundId.EnemyHit;

    private const float UninitializedValue = -1f;
    private const float MinValidValue = 0f;

    private float _lastHp = UninitializedValue;
    private float _lastArmor = UninitializedValue;
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        if (TargetEnemy == null)
        {
            TargetEnemy = GetComponent<Enemy>();
        }
    }

    private void OnEnable()
    {
        _lastHp = UninitializedValue;
        _lastArmor = UninitializedValue;

        if (TargetEnemy != null)
        {
            TargetEnemy.OnHealthChanged += HandleHealthChanged;
            TargetEnemy.OnArmorChanged += HandleArmorChanged;
        }
    }

    private void OnDisable()
    {
        if (TargetEnemy != null)
        {
            TargetEnemy.OnHealthChanged -= HandleHealthChanged;
            TargetEnemy.OnArmorChanged -= HandleArmorChanged;
        }
    }
    #endregion

    #region Private Methods
    private void HandleHealthChanged(float currentHp, float maxHp)
    {
        if (_lastHp >= MinValidValue && currentHp < _lastHp)
        {
            SoundManager.Instance.PlaySfx(HitSfxId);
        }

        _lastHp = currentHp;
    }

    private void HandleArmorChanged(float currentArmor, float maxArmor)
    {
        if (_lastArmor >= MinValidValue && currentArmor < _lastArmor)
        {
            SoundManager.Instance.PlaySfx(HitSfxId);
        }

        _lastArmor = currentArmor;
    }
    #endregion
}
