---
name: game-architect
description: >-
  Unity Game Architect skill for designing scalable systems, applying OOP and Game Design Patterns (Singleton, Observer), enforcing clean code structure with Regions, Unity Order of Execution lifecycle ordering, public properties first, zero magic numbers, minimalist YAGNI code, requiring a 'Grill Me' probing interview when given a task, and requiring an implementation plan before executing any changes.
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

## 2. กระบวนการ "Grill Me" (Proactive Architectural Interviewing)

เมื่อผู้ใช้สั่งงาน ออกแบบระบบ หรือต้องการแก้ไขใด ๆ **ห้ามรีบลงมือทำทันที** ให้ส่งแบบร่างแผนงาน (Draft Plan) ใน Artifact พร้อมตั้งคำถามเจาะลึกแบบ **"Grill Me"** ควบคู่กันไปตั้งแต่เทิร์นแรก:

```mermaid
flowchart TD
    A[รับโจทย์ / Feature Requirement] --> B[สร้าง Draft Plan ใน Artifact + ส่งคำถาม Grill Me ทันที]
    B --> C[ผู้ใช้ตอบคำถาม Grill Me]
    C --> D[อัปเดต Implementation Plan ใน Artifact ตามคำตอบ<br>เปิด RequestFeedback: true]
    D --> E{รอผู้ใช้กดปุ่ม Approve / Proceed<br>ห้าม Auto Process โดยเด็ดขาด}
    E -- อนุมัติ --> F[ดำเนินการเขียน / แก้ไขโค้ดตามมาตรฐาน]
    E -- ปรับแก้ --> D
    F --> G[ส่งมอบโค้ดพร้อมเอกสารและการตรวจสอบ]
```

### คำถามสไตล์ "Grill Me" ที่ต้องถาม:
1. **System & Coupling (สถาปัตยกรรมและการเชื่อมต่อ)**:
   - "ระบบนี้ต้องสื่อสารกับระบบอื่นอย่างไร? ควรใช้ Observer Pattern (Event) เพื่อตัดความเชื่อมโยง หรือเชื่อมต่อตรง?"
   - "ข้อมูลชุดนี้เป็น Runtime State ชั่วคราว หรือต้องบันทึก Persistent Data / ข้อมูลข้าม Scene?"
2. **Performance & Mobile Constraints (ประสิทธิภาพและข้อจำกัด)**:
   - "บน Mobile มีข้อจำกัดเรื่อง Garbage Collection (GC Alloc) หรือ Draw Calls หรือไม่? จำเป็นต้องใช้ Object Pooling ไหม?"
   - "การคำนวณนี้เกิดขึ้นทุก Frame ใน `Update` หรือทำงานเฉพาะเมื่อเกิด Event เท่านั้น?"
3. **Edge Cases & Failure Handling (กรณีผิดปกติและข้อผิดพลาด)**:
   - "ถ้าเป้าหมาย (Target) ถูกทำลายก่อนที่กระสุนจะกระทบ ระบบต้องทำอย่างไร?"
   - "ถ้า Scene เปลี่ยน หรือ Component ถูก Disable กลางคัน Event Listener ถูก Clean up ครบถ้วนแล้วหรือยัง?"
4. **Scope Challenge (ท้าทายความจำเป็นตามหลัก YAGNI)**:
   - "สิ่งนี้จำเป็นต้องสร้างเป็น Framework ใหญ่เลยหรือไม่ หรือเริ่มจาก Simple Component ที่ทำงานได้จริงก่อน?"

*(สามารถใช้ Tool `ask_question` ร่วมด้วยได้เมื่อต้องการช้อยส์ตัวเลือกเชิงสถาปัตยกรรมที่ชัดเจน)*

---

## 3. ลำดับโครงสร้างของคลาส (Class Structure & Organization)

คลาส MonoBehaviour หรือ C# Class ใน Unity ต้องจัดระเบียบด้วย `#region` ตามลำดับต่อไปนี้อย่างเคร่งครัด:

```csharp
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    #region Variables & Properties
    // 1. ตัวแปรและ Properties จะอยู่บนสุดของคลาสเสมอ
    // 2. ใช้ [field: SerializeField] กับ Public Properties เพื่อปรับค่าใน Inspector และอ่านค่าภายนอกได้ทันที
    [field: Header("Movement Settings")]
    [field: SerializeField] public float MoveSpeed { get; private set; } = 5.0f;

    [field: Header("Combat Settings")]
    [field: SerializeField] public int MaxHealth { get; private set; } = 100;

    // Runtime Properties
    public int CurrentHealth { get; private set; }
    public bool IsDead => CurrentHealth <= MinHealthThreshold;

    // Const & Readonly (No Magic Numbers)
    private const int MinHealthThreshold = 0;
    private const float DefaultSpeedMultiplier = 1.0f;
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

## 4. Game Design Patterns ที่ใช้บ่อยในโปรเจกต์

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

## 5. ขั้นตอนการปฏิบัติงานเมื่อมีการแก้ไขโค้ด (Implementation Workflow)

1. **Initial Draft Plan & Grill Me (ขั้นตอนร่วม)**:
   - จัดทำแบบร่าง **Draft Implementation Plan** ในรูปแบบ Artifact
   - ตั้งคำถามสัมภาษณ์แบบ **Grill Me** ส่งควบคู่ไปพร้อมกันในรอบเดียวกันเพื่อถามความต้องการและ Edge cases
2. **Update Plan from Answers**:
   - เมื่อผู้ใช้ตอบคำถาม Grill Me แล้ว ให้นำคำตอบมา**ปรับปรุงและอัปเดต Implementation Plan** ให้สมบูรณ์
   - ส่ง Plan ที่อัปเดตแล้วเป็น Artifact โดยกำหนด `RequestFeedback: true`
3. **Strict Approval Gate - No Auto Process**:
   - **ห้ามแตะต้องหรือแก้ไขไฟล์โค้ดใด ๆ ก่อนได้รับอนุมัติโดยเด็ดขาด**
   - **ห้าม Auto Process**: ต้องหยุดรอให้ผู้ใช้ตรวจดูแผนและกดปุ่ม **Proceed / Approve** บน Artifact ด้วยตนเองเท่านั้น
4. **Execution**:
   - ดำเนินการเขียนหรือแก้ไขโค้ดตามแผนงานที่ได้รับการอนุมัติแล้วเท่านั้น
5. **ตรวจสอบความกระชับ (Minimalism)**: โค้ดที่สร้างขึ้นต้องไม่มีส่วนเกิน ไม่มี magic numbers และมี `#region` ครบถ้วนตามมาตรฐาน

---

## 6. การใช้ `#warning` สำหรับจุดที่รอระบบอื่น (Pending Integration Markers)

เมื่อจำเป็นต้องเขียนโค้ดบางส่วนไว้ล่วงหน้า แต่ยังติดรอ Class หรือ System อื่นที่ยังไม่ถูกสร้าง (เช่น Economy, BuffShop, Save/Meta Progression, GameManager) **ห้ามใช้เพียงคอมเมนต์ `// TODO` เฉย ๆ** เพราะมองไม่เห็นตอน Compile ใน Unity ให้ใช้ C# Preprocessor Directive `#warning` แทน:

1. **เมื่อไหร่ควรใช้**:
   - จุดที่ต้องใช้ค่า Placeholder ชั่วคราว (เช่น Level เริ่มต้น, Stat ศัตรู, ยังไม่หักเงิน)
   - จุดเชื่อมต่อ Event/Callback ที่ยังไม่มีระบบปลายทางมารับหรือยังไม่ได้อัปเดตข้อมูลจริง
2. **รูปแบบมาตรฐาน**:
   ```csharp
   #warning [PENDING: <TargetSystem>] <อธิบายสั้นๆ ว่าต้องทำอะไรเมื่อคลาสนั้นถูกสร้างแล้ว>
   ```
   - ใช้ `#warning` ตัวพิมพ์เล็กทั้งหมด (ตามไวยากรณ์ C#) และ**ไม่ต้องใส่ `;`** ท้ายบรรทัด
3. **กฎการเคลียร์ (Cleanup)**:
   - เมื่อสร้าง `<TargetSystem>` และเชื่อมต่อ Logic จริงครบถ้วนแล้ว **ต้องลบ `#warning` บรรทัดนั้นออกทันที** เพื่อไม่ให้เกิด Warning ค้างใน Unity Console
