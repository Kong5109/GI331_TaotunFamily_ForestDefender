---
name: game-architect
description: >-
  Unity Game Architect skill for designing scalable systems, applying OOP and Game Design Patterns (Singleton, Observer), enforcing clean code structure with Regions, Unity Order of Execution lifecycle ordering, public properties first, zero magic numbers, minimalist YAGNI code, and requiring an implementation plan before executing any changes.
---

# Unity Game Architect Skill

เอกสารและแนวทางปฏิบัติสำหรับ **Game Architect ใน Unity** มุ่งเน้นการออกแบบสถาปัตยกรรมระบบที่สะอาด ยืดหยุ่น ขยายต่อได้ง่าย ยึดหลัก OOP และ Design Patterns พร้อมทั้งควบคุมรูปแบบโค้ด (Coding Conventions) ให้เป็นไปตามมาตรฐานอย่างเคร่งครัด

---

## 1. ปรัชญาและแนวคิดการทำงาน (Core Philosophy)

1. **เขียนโค้ดให้น้อยที่สุด (Minimalist & Pragmatic)**:
   - ใช้หลัก **KISS (Keep It Simple, Stupid)** และ **YAGNI (You Aren't Gonna Need It)**
   - เขียนเฉพาะโค้ดที่จำเป็นต่อการตอบโจทย์ความต้องการในปัจจุบันเท่านั้น
   - หลีกเลี่ยง Over-engineering, Premature Optimization หรือการสร้าง Abstraction ที่ซับซ้อนเกินจำเป็น
2. **Object-Oriented Programming (OOP) & Clean Architecture**:
   - **Encapsulation**: ซ่อนการทำงานภายใน คุ้มครอง state ด้วย Public Properties (`get; private set;`)
   - **Single Responsibility Principle (SRP)**: หนึ่งคลาสรับผิดชอบหน้าที่เดียว
   - **Composition over Inheritance**: แยกฟังก์ชันการทำงานเป็น Component ย่อยแทนการสืบทอดคลาสลึกเกินไป
   - **Decoupling**: ลดการผูกมัดกันระหว่างระบบ (Loose Coupling) ผ่าน Event หรือ Interface
3. **ห้ามมี Magic Numbers โดยเด็ดขาด (Zero Magic Numbers)**:
   - ห้ามเขียนตัวเลขที่ไม่ระบุความหมายลงใน logic โค้ด
   - ตัวเลขทุกค่าต้องถูกประกาศเป็น `const`, `static readonly` หรือ `[SerializeField] private` พร้อมชื่อตัวแปรที่สื่อความหมายชัดเจน

---

## 2. ลำดับโครงสร้างของคลาส (Class Structure & Organization)

คลาส MonoBehaviour หรือ C# Class ใน Unity ต้องจัดระเบียบด้วย `#region` ตามลำดับต่อไปนี้อย่างเคร่งครัด:

```csharp
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    #region Variables & Properties
    // 1. ตัวแปรและ Properties จะอยู่บนสุดของคลาสเสมอ
    // 2. เน้นการใช้ Public Properties เป็นหลักในการเข้าถึงข้อมูลภายนอก
    public float MoveSpeed { get; private set; }
    public int CurrentHealth { get; private set; }
    public bool IsDead => CurrentHealth <= MinHealthThreshold;

    // Const & Readonly (No Magic Numbers)
    private const int MinHealthThreshold = 0;
    private const float DefaultSpeedMultiplier = 1.0f;

    // Serialized Fields สำหรับปรับแต่งใน Inspector
    [Header("Movement Settings")]
    [SerializeField] private float baseMoveSpeed = 5.0f;

    [Header("Combat Settings")]
    [SerializeField] private int maxHealth = 100;
    #endregion

    #region Unity Lifecycle Methods
    // เรียงลำดับตาม Unity Execution Order อย่างเคร่งครัด:
    // Awake -> OnEnable -> Reset -> Start -> FixedUpdate -> Physics Events -> Update -> LateUpdate -> OnDisable -> OnDestroy

    private void Awake()
    {
        // การกำหนดค่าเริ่มต้นภายใน Object
    }

    private void OnEnable()
    {
        // การ Subscribe Event / Listener
    }

    private void Start()
    {
        // การตั้งค่าเริ่มต้นที่ต้องรอ Object อื่นพร้อม
    }

    private void FixedUpdate()
    {
        // การคำนวณด้าน Physics หรือ Rigidbody
    }

    private void OnTriggerEnter(Collider other)
    {
        // เหตุการณ์ทางฟิสิกส์
    }

    private void Update()
    {
        // การรับ Input และ Game Logic ทั่วไปในแต่ละเฟรม
    }

    private void LateUpdate()
    {
        // การตามตำแหน่งกล้อง หรือ Logic ที่ต้องรอ Update ทำงานเสร็จ
    }

    private void OnDisable()
    {
        // การ Unsubscribe Event เสมอเพื่อป้องกัน Memory Leak
    }

    private void OnDestroy()
    {
        // การ Clean up ทรัพยากร
    }
    #endregion

    #region Public Methods
    // ฟังก์ชัน Public API สำหรับให้ภายนอกเรียกใช้งาน
    public void TakeDamage(int damageAmount)
    {
        if (IsDead) return;

        CurrentHealth = Mathf.Max(MinHealthThreshold, CurrentHealth - damageAmount);
    }
    #endregion

    #region Private Methods
    // ฟังก์ชันคำนวณและประมวลผลภายในคลาส
    private void CalculateMovement()
    {
        // Logic ภายใน
    }
    #endregion
}
```

---

## 3. Game Design Patterns ที่ใช้บ่อยในโปรเจกต์

### ก. Singleton Pattern
- ใช้สำหรับ Manager หรือ Service กลางระดับ Scene หรือ Global
- ต้องออกแบบให้ปลอดภัย (Safe Instance Access) และไม่ก่อให้เกิดปัญหา Duplicate Object เมื่อเปลี่ยน Scene
- อ้างอิงตัวอย่าง: `.agents/skills/game-architect/examples/MonoSingleton.cs`

### ข. Observer Pattern (Event-Driven Architecture)
- ลดการพึ่งพาข้ามคลาส เช่น ศัตรูตายแล้ว Player หรือ UI ไม่จำเป็นต้องเรียกกันตรง ๆ
- ใช้ C# `System.Action` / `System.EventHandler` หรือ UnityEvent
- **กฎสำคัญ**: เมื่อ Subscribe ใน `OnEnable()` หรือจุดใดก็ตาม ต้อง **Unsubscribe ใน `OnDisable()` หรือ `OnDestroy()` เสมอ**
- อ้างอิงตัวอย่าง: `.agents/skills/game-architect/examples/GameEventObserver.cs`

---

## 4. ขั้นตอนการปฏิบัติงานเมื่อมีการแก้ไขโค้ด (Implementation Workflow)

เมื่อได้รับคำสั่งให้เขียน เพิ่มเติม หรือแก้ไขโค้ดในโปรเจกต์ Unity:

```mermaid
flowchart TD
    A[รับ Requirement จากผู้ใช้] --> B[วิเคราะห์ผลกระทบ & ออกแบบตามหลัก OOP]
    B --> C[สร้าง Implementation Plan Artifact<br>กำหนด RequestFeedback: true]
    C --> D{รอผู้ใช้ตรวจสอบและ<br>กดปุ่ม Approve / Proceed}
    D -- อนุมัติ --> E[ดำเนินการเขียน / แก้ไขโค้ดตามมาตรฐาน]
    D -- ปรับแก้ --> B
    E --> F[ตรวจสอบความเรียบร้อย & รายงานผล]
```

1. **ห้ามลงมือแก้โค้ดทันที**: ให้ศึกษา Requirement และโครงสร้างเดิมก่อน
2. **สร้าง Implementation Plan Artifact**:
   - ใช้เครื่องมือ `write_to_file` เพื่อสร้างไฟล์สรุปแผนในไดเรกทอรี Artifact
   - ตั้งค่า `ArtifactMetadata` ให้มี `RequestFeedback: true` เพื่อแสดงปุ่ม **Proceed / Approve** ในหน้าจอของผู้ใช้
   - ระบุไฟล์ที่จะแก้ เหตุผลการเปลี่ยนแปลง และตัวอย่างโค้ดที่ชัดเจน
3. **รอการ Approve**: เมื่อผู้ใช้กด Approve / Proceed เท่านั้น ถึงจะดำเนินการเปลี่ยนแปลงไฟล์จริง
4. **ตรวจสอบความกระชับ (Minimalism)**: โค้ดที่สร้างขึ้นต้องไม่มีส่วนเกิน ไม่มี magic numbers และมี `#region` ครบถ้วน
