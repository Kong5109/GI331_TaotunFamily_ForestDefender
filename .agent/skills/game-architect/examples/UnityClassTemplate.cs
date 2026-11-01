using UnityEngine;

/// <summary>
/// Template คลาสมาตรฐานสำหรับ Unity MonoBehaviour
/// เรียงลำดับตัวแปรและ Method ตาม Order of Execution พร้อมใช้ #region แบ่งโซน
/// </summary>
public class UnityClassTemplate : MonoBehaviour
{
    #region Variables & Properties
    // ---------------------------------------------------------
    // 1. Properties: เน้นใช้ Public Property เป็นหลักในการเข้าถึงภายนอก
    // ---------------------------------------------------------
    public float MoveSpeed { get; private set; }
    public int CurrentHealth { get; private set; }
    public bool IsAlive => CurrentHealth > ZeroHealthValue;

    // ---------------------------------------------------------
    // 2. Constants & Static Readonly: ป้องกัน Magic Numbers ทั้งหมด
    // ---------------------------------------------------------
    private const int ZeroHealthValue = 0;
    private const float MinDeltaTimeThreshold = 0.0001f;

    // ---------------------------------------------------------
    // 3. Serialized Backing Fields: สำหรับปรับแต่งค่าผ่าน Inspector
    // ---------------------------------------------------------
    [Header("Configuration")]
    [SerializeField] private float defaultMoveSpeed = 5.0f;
    [SerializeField] private int maxHealth = 100;
    #endregion

    #region Unity Lifecycle Methods
    // ---------------------------------------------------------
    // เรียงตาม Unity Execution Order อย่างเคร่งครัด
    // ---------------------------------------------------------
    
    private void Awake()
    {
        // 1. Awake: กำหนดค่าเริ่มต้นภายในวัตถุเอง
        CurrentHealth = maxHealth;
        MoveSpeed = defaultMoveSpeed;
    }

    private void OnEnable()
    {
        // 2. OnEnable: ทำการผูก Event / Observer Listener
    }

    private void Reset()
    {
        // 3. Reset: ค่าเริ่มต้นอัตโนมัติเมื่อกด Reset ใน Inspector (Editor Only)
        defaultMoveSpeed = 5.0f;
        maxHealth = 100;
    }

    private void Start()
    {
        // 4. Start: การเชื่อมโยงกับ Object ภายนอกหรือระบบอื่น
    }

    private void FixedUpdate()
    {
        // 5. FixedUpdate: การประมวลผลฟิสิกส์ตามรอบเวลาคงที่
    }

    private void OnTriggerEnter(Collider other)
    {
        // 6. Physics Callbacks: ตรวจสอบการชนหรือ Trigger
    }

    private void Update()
    {
        // 7. Update: รับค่า Input และประมวลผล Logic ในแต่ละ Frame
    }

    private void LateUpdate()
    {
        // 8. LateUpdate: การประมวลผลที่ต้องรอทุก Update เสร็จสิ้น (เช่น Camera Following)
    }

    private void OnDisable()
    {
        // 9. OnDisable: ยกเลิกการ Subscribe Event ทุกตัว เพื่อป้องกัน Memory Leak
    }

    private void OnDestroy()
    {
        // 10. OnDestroy: ล้างทรัพยากรเมื่อ Object ถูกทำลาย
    }
    #endregion

    #region Public Methods
    // ---------------------------------------------------------
    // Public API สำหรับให้คลาสอื่นเรียกใช้งาน
    // ---------------------------------------------------------
    
    public void ApplyDamage(int amount)
    {
        if (!IsAlive || amount <= 0) return;

        CurrentHealth = Mathf.Max(ZeroHealthValue, CurrentHealth - amount);
    }

    public void SetSpeed(float newSpeed)
    {
        MoveSpeed = Mathf.Max(0f, newSpeed);
    }
    #endregion

    #region Private Methods
    // ---------------------------------------------------------
    // Internal Helper Methods: ทำงานเฉพาะภายในคลาส เขียนให้สั้นและกระชับ
    // ---------------------------------------------------------
    
    private void ResetToDefault()
    {
        CurrentHealth = maxHealth;
        MoveSpeed = defaultMoveSpeed;
    }
    #endregion
}
