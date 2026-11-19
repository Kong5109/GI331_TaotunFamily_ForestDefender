using UnityEngine;

/// <summary>
/// Handles area-of-effect explosion damage on spawn using stats from the firing tower's projectile.
/// </summary>
public class ExplosionArea : MonoBehaviour
{
    #region Variables & Properties
    [field: Header("Explosion Settings")]
    [field: SerializeField] public float ExplosionRadius { get; private set; } = DefaultExplosionRadius;
    [field: SerializeField] public LayerMask EnemyLayer { get; private set; }
    [field: SerializeField] public float DestroyDelaySeconds { get; private set; } = DefaultDestroyDelaySeconds;

    private const float DefaultExplosionRadius = 2.5f;
    private const float DefaultDestroyDelaySeconds = 0.5f;
    private const int HitBufferSize = 32;

    private readonly Collider2D[] _hitBuffer = new Collider2D[HitBufferSize];
    private ContactFilter2D _contactFilter;
    private bool _isFilterInitialized;
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        InitializeContactFilter();
    }
    #endregion

    #region Public Methods
    /// <summary>
    /// Deals AoE damage to all alive enemies within ExplosionRadius, then destroys this object after DestroyDelaySeconds.
    /// </summary>
    public void Explode(float damage, bool isCrit, float critMultiplier)
    {
        InitializeContactFilter();

        int hitCount = Physics2D.OverlapCircle(transform.position, ExplosionRadius, _contactFilter, _hitBuffer);
        for (int i = 0; i < hitCount; i++)
        {
            Collider2D hitCollider = _hitBuffer[i];
            if (hitCollider == null) continue;

            if (hitCollider.TryGetComponent<Enemy>(out var enemy) && !enemy.IsDead)
            {
                enemy.TakeDamage(damage, isCrit, critMultiplier);
            }
        }

        Destroy(gameObject, DestroyDelaySeconds);
    }
    #endregion

    #region Private Methods
    private void InitializeContactFilter()
    {
        if (_isFilterInitialized) return;

        _contactFilter = new ContactFilter2D
        {
            useLayerMask = true,
            layerMask = EnemyLayer,
            useTriggers = true
        };
        _isFilterInitialized = true;
    }
    #endregion
}

