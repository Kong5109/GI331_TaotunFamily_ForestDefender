using System;
using System.Collections.Generic;
using UnityEngine;

public class Enemy : MonoBehaviour
{
    #region Variables & Properties
    [field: Header("Enemy Base Stats")]
    [field: SerializeField] public float DefaultHP { get; private set; } = 50f;
    [field: SerializeField] public float DefaultArmor { get; private set; } = 20f;
    [field: SerializeField] public float Speed { get; private set; } = 2.5f;
    [field: SerializeField] public int Damage { get; private set; } = 1;
    [field: SerializeField] public int GoldReward { get; private set; } = DefaultGoldReward;

    public float MaxHP { get; private set; }
    public float CurrentHP { get; private set; }
    public float MaxArmor { get; private set; }
    public float CurrentArmor { get; private set; }
    public bool IsDead => CurrentHP <= ZeroValue;

    public static event Action<Vector3, float, bool, bool> OnAnyEnemyDamaged;
    public static event Action<Vector3, int> OnAnyEnemyGoldDropped;

    public event Action<Enemy> OnDied;
    public event Action<float, float> OnHealthChanged;
    public event Action<float, float> OnArmorChanged;

    private const float ZeroValue = 0f;
    private const int ZeroInt = 0;
    private const int DefaultGoldReward = 5;
    private const float DefaultSpeedMultiplier = 1f;
    private const float MinSpeedMultiplier = 0.1f;
    private const float WaypointArrivalThreshold = 0.05f;
    private const float GlobalSpeedMultiplier = 1f / 3f;

    private List<Transform> waypoints;
    private int currentWaypointIndex;
    private float statusSpeedMultiplier = DefaultSpeedMultiplier;
    private bool isInitialized;
    #endregion

    #region Unity Lifecycle Methods
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (IsDead) return;

        if (other.TryGetComponent<CoreTower>(out var core))
        {
            Attack(core);
        }
    }

    private void Update()
    {
        if (!isInitialized || IsDead) return;

        Run();
    }
    #endregion

    #region Public Methods
    public void Initialize(List<Transform> pathWaypoints, float hp, float armor, float speed, int damage)
    {
        waypoints = pathWaypoints;
        currentWaypointIndex = 0;

        MaxHP = hp > ZeroValue ? hp : DefaultHP;
        CurrentHP = MaxHP;
        MaxArmor = armor >= ZeroValue ? armor : DefaultArmor;
        CurrentArmor = MaxArmor;
        Speed = speed > ZeroValue ? speed : Speed;
        Damage = damage > 0 ? damage : Damage;
        statusSpeedMultiplier = DefaultSpeedMultiplier;

        if (waypoints != null && waypoints.Count > 0 && waypoints[0] != null)
        {
            transform.position = waypoints[0].position;
        }

        isInitialized = true;
        gameObject.SetActive(true);
        OnHealthChanged?.Invoke(CurrentHP, MaxHP);
        OnArmorChanged?.Invoke(CurrentArmor, MaxArmor);
    }

    public void SetSpeedMultiplier(float multiplier)
    {
        statusSpeedMultiplier = Mathf.Clamp(multiplier, MinSpeedMultiplier, DefaultSpeedMultiplier);
    }

    public void Run()
    {
        if (waypoints == null || currentWaypointIndex >= waypoints.Count) return;

        MoveTowardsCurrentWaypoint();
    }

    public void TakeDamage(float rawDamage, bool isCrit, float critMultiplier)
    {
        if (IsDead) return;

        bool hitArmor = CurrentArmor > ZeroValue;
        float dealtDamage;

        // กฎเกณฑ์ Type A: หากมีเกราะอยู่ จะไม่สามารถติดคริติคอลได้ทั้งก้อน
        if (hitArmor)
        {
            dealtDamage = rawDamage;

            if (dealtDamage <= CurrentArmor)
            {
                CurrentArmor -= dealtDamage;
                OnArmorChanged?.Invoke(CurrentArmor, MaxArmor);
            }
            else
            {
                float excessDamage = dealtDamage - CurrentArmor;
                CurrentArmor = ZeroValue;
                CurrentHP = Mathf.Max(ZeroValue, CurrentHP - excessDamage);
                OnArmorChanged?.Invoke(CurrentArmor, MaxArmor);
                OnHealthChanged?.Invoke(CurrentHP, MaxHP);
            }
        }
        else
        {
            dealtDamage = isCrit ? rawDamage * critMultiplier : rawDamage;
            CurrentHP = Mathf.Max(ZeroValue, CurrentHP - dealtDamage);
            OnHealthChanged?.Invoke(CurrentHP, MaxHP);
        }

        OnAnyEnemyDamaged?.Invoke(transform.position, dealtDamage, isCrit && !hitArmor, hitArmor);

        if (IsDead)
        {
            if (GoldReward > ZeroInt)
            {
                if (GameSession.Instance != null)
                {
                    GameSession.Instance.AddGold(GoldReward);
                }

                OnAnyEnemyGoldDropped?.Invoke(transform.position, GoldReward);
            }

            Dead();
        }
    }

    public void Attack(CoreTower core)
    {
        if (core != null)
        {
            core.TakeDamage(Damage);
        }

        Dead();
    }

    public void Dead()
    {
        isInitialized = false;
        OnDied?.Invoke(this);
        gameObject.SetActive(false);
    }
    #endregion

    #region Private Methods
    private void MoveTowardsCurrentWaypoint()
    {
        Transform targetWaypoint = waypoints[currentWaypointIndex];
        if (targetWaypoint == null) return;

        Vector3 currentPos = transform.position;
        Vector3 targetPos = targetWaypoint.position;

        transform.position = Vector3.MoveTowards(currentPos, targetPos, Speed * GlobalSpeedMultiplier * statusSpeedMultiplier * Time.deltaTime);

        if (Vector3.Distance(transform.position, targetPos) <= WaypointArrivalThreshold)
        {
            currentWaypointIndex++;
        }
    }
    #endregion
}

