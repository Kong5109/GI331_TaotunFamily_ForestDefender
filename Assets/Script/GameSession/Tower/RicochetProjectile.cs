using UnityEngine;

/// <summary>
/// Projectile variant that ricochets to nearby unhit enemies up to MaxBounceCount times.
/// </summary>
public class RicochetProjectile : Projectile
{
    #region Variables & Properties
    [field: Header("Ricochet Settings")]
    [field: SerializeField] public int MaxBounceCount { get; private set; } = DefaultMaxBounceCount;
    [field: SerializeField] public float BounceRange { get; private set; } = DefaultBounceRange;
    [field: SerializeField] public LayerMask EnemyLayer { get; private set; }

    private const int DefaultMaxBounceCount = 2;
    private const float DefaultBounceRange = 4f;
    private const int ZeroCount = 0;
    private const int HitBufferSize = 32;

    private readonly Collider2D[] _hitBuffer = new Collider2D[HitBufferSize];
    private ContactFilter2D _contactFilter;
    private int _remainingBounces;
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        _contactFilter = new ContactFilter2D
        {
            useLayerMask = true,
            layerMask = EnemyLayer,
            useTriggers = true
        };
    }
    #endregion

    #region Protected Methods
    protected override void OnInitialize()
    {
        _remainingBounces = Mathf.Max(ZeroCount, MaxBounceCount);
    }

    protected override void OnEnemyHit(Enemy enemy)
    {
        DoDamage(enemy);

        if (_remainingBounces <= ZeroCount)
        {
            Despawn();
            return;
        }

        Enemy nextTarget = FindNearestUnhitEnemy();
        if (nextTarget == null)
        {
            Despawn();
            return;
        }

        _remainingBounces--;
        Vector2 bounceDirection = (Vector2)(nextTarget.transform.position - transform.position);
        SetDirection(bounceDirection);
    }
    #endregion

    #region Private Methods
    private Enemy FindNearestUnhitEnemy()
    {
        int hitCount = Physics2D.OverlapCircle(transform.position, BounceRange, _contactFilter, _hitBuffer);
        Enemy nearestEnemy = null;
        float shortestSqrDistance = float.MaxValue;

        for (int i = 0; i < hitCount; i++)
        {
            Collider2D hitCollider = _hitBuffer[i];
            if (hitCollider == null) continue;

            if (!hitCollider.TryGetComponent<Enemy>(out var candidate)) continue;
            if (candidate.IsDead || HasHitEnemy(candidate)) continue;

            float sqrDistance = (candidate.transform.position - transform.position).sqrMagnitude;
            if (sqrDistance < shortestSqrDistance)
            {
                shortestSqrDistance = sqrDistance;
                nearestEnemy = candidate;
            }
        }

        return nearestEnemy;
    }
    #endregion
}

