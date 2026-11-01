using System;
using UnityEngine;

/// <summary>
/// ตัวอย่างการนำ Observer Pattern มาใช้งานด้วย C# Action / Event
/// ช่วยลดการพึ่งพาข้ามระบบ (Decoupling) เช่น แจ้งเตือนเมื่อเลือดเปลี่ยนหรือตาย
/// </summary>
public class HealthSystem : MonoBehaviour
{
    #region Variables & Properties
    // Events สำหรับให้ระบบภายนอก (เช่น UI, Sound, VFX) เข้ามาสังเกตการณ์ (Observer)
    public static event Action<int, int> OnHealthChanged; // (currentHealth, maxHealth)
    public static event Action OnDeath;

    // Public Properties
    public int CurrentHealth { get; private set; }
    public int MaxHealth => maxHealth;
    public bool IsDead => CurrentHealth <= ZeroHealth;

    // Constants เพื่อป้องกัน Magic Number
    private const int ZeroHealth = 0;

    // Serialized Fields
    [Header("Health Settings")]
    [SerializeField] private int maxHealth = 100;
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        CurrentHealth = maxHealth;
    }

    private void Start()
    {
        // แจ้งเตือนค่าเริ่มต้นไปยัง Observers
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    private void OnDisable()
    {
        // ในระบบทั่วไป ให้มั่นใจว่าไม่ทิ้ง Listener ค้างไว้
    }
    #endregion

    #region Public Methods
    public void TakeDamage(int damage)
    {
        if (IsDead || damage <= 0) return;

        CurrentHealth = Mathf.Max(ZeroHealth, CurrentHealth - damage);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);

        if (IsDead)
        {
            OnDeath?.Invoke();
        }
    }

    public void Heal(int amount)
    {
        if (IsDead || amount <= 0) return;

        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }
    #endregion
}

/// <summary>
/// ตัวอย่าง Observer Class ที่ทำหน้าที่เป็นผู้สังเกตการณ์ (Listener)
/// ปฏิบัติตามกฎการ Subscribe ใน OnEnable และ Unsubscribe ใน OnDisable อย่างเคร่งครัด
/// </summary>
public class HealthUIObserver : MonoBehaviour
{
    #region Variables & Properties
    public bool IsActiveObserver => isActiveAndEnabled;
    #endregion

    #region Unity Lifecycle Methods
    private void OnEnable()
    {
        // Subscribe เมื่อ Component เปิดใช้งาน
        HealthSystem.OnHealthChanged += HandleHealthChanged;
        HealthSystem.OnDeath += HandleDeath;
    }

    private void OnDisable()
    {
        // Unsubscribe ทันทีเมื่อ Component ปิดใช้งาน ป้องกัน Memory Leak เด็ดขาด
        HealthSystem.OnHealthChanged -= HandleHealthChanged;
        HealthSystem.OnDeath -= HandleDeath;
    }
    #endregion

    #region Private Methods
    private void HandleHealthChanged(int current, int max)
    {
        // อัปเดต UI เช่น Health Bar หรือ Text
    }

    private void HandleDeath()
    {
        // แสดง Game Over หรือ Effect
    }
    #endregion
}
