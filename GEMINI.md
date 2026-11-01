# Unity Game Architect Guidelines & Coding Standards

โปรเจกต์นี้ใช้มาตรฐานการออกแบบสถาปัตยกรรมและระเบียบการเขียนโค้ดสำหรับ Unity ตามหลัก Game Architect ดังนี้:

---

## 1. การจัดระเบียบตัวแปรและโครงสร้างคลาส (Code Structure & Region Ordering)

1. **ตัวแปรและ Properties อยู่บนสุดของคลาสเสมอ**:
   - เน้นใช้ **Public Properties** เป็นหลักสำหรับการเข้าถึงค่าภายนอก (`public float Speed { get; private set; }`)
   - ใช้ `[SerializeField] private` สำหรับตัวแปรที่ต้องการแสดงผลและปรับค่าใน Inspector
2. **แบ่งโซนโค้ดด้วย `#region` อย่างชัดเจน** เรียงลำดับดังนี้:
   - `#region Variables & Properties`
   - `#region Unity Lifecycle Methods`
   - `#region Public Methods`
   - `#region Private Methods`
3. **Unity Lifecycle Methods ต้องเรียงลำดับตาม Order of Execution อย่างเคร่งครัด**:
   - `Awake()`
   - `OnEnable()`
   - `Reset()` (ถ้ามี)
   - `Start()`
   - `FixedUpdate()`
   - `OnTriggerEnter` / `OnTriggerExit` / `OnCollisionEnter` / `OnCollisionExit` (ถ้ามี)
   - `Update()`
   - `LateUpdate()`
   - `OnDisable()`
   - `OnDestroy()`
4. ถัดจาก Lifecycle Methods จึงเป็น **Public Methods** และตามด้วย **Private Methods** ท้ายสุด

---

## 2. ปรัชญาการเขียนโค้ด (Coding Philosophy)

1. **เขียนโค้ดให้น้อย เอาเท่าที่จำเป็น (Minimalist, KISS & YAGNI)**:
   - เขียนเฉพาะสิ่งที่จำเป็นเพื่อให้บรรลุเป้าหมายตาม Requirement เท่านั้น
   - หลีกเลี่ยง Over-engineering หรือสร้างคลาส/Interface ที่ยังไม่จำเป็นต้องใช้
2. **ห้ามมี Magic Numbers (Zero Magic Numbers)**:
   - ห้ามใส่ตัวเลขที่ไม่มีความหมายชัดเจนลงใน Logic (เช่น `5f`, `100`, `0.5f`)
   - ตัวเลขทุกค่าต้องถูกแปลงเป็น `const`, `static readonly` หรือ Serialized Field ที่มีชื่อสื่อความหมายชัดเจน

---

## 3. สถาปัตยกรรมและ Design Patterns

1. **Object-Oriented Programming (OOP)**:
   - Encapsulation อย่างเข้มงวด ซ่อน state ภายใน
   - ลด Coupling โดยใช้ Event / Observer Pattern แทนการอ้างอิงข้ามคลาสโดยตรง
2. **Singleton Pattern**:
   - ใช้ generic base class หรือจำกัดการใช้งานเท่าที่จำเป็น
3. **Observer Pattern**:
   - ใช้ C# `Action` หรือ `UnityEvent`
   - **สำคัญ**: ทุกครั้งที่ Subscribe event ใน `OnEnable()` ต้อง Unsubscribe ใน `OnDisable()` หรือ `OnDestroy()` เสมอ เพื่อป้องกัน Memory Leak

---

## 4. ขั้นตอนการแก้ไขหรือพัฒนาโค้ด (Mandatory Implementation Workflow)

เมื่อได้รับคำสั่งให้เขียนหรือแก้ไขโค้ดใด ๆ:
1. **ห้ามแก้ไขไฟล์โค้ดทันที**
2. จัดทำ **Implementation Plan** เป็น Artifact ผ่าน `write_to_file` โดยต้องระบุ `ArtifactMetadata` ดังนี้:
   ```json
   {
     "RequestFeedback": true,
     "UserFacing": true,
     "Summary": "สรุปแผนงานการเปลี่ยนแปลง..."
   }
   ```
3. รอให้ผู้ใช้กดปุ่ม **Approve (Proceed)** บน Artifact เสียก่อน
4. เมื่อได้รับการอนุมัติแล้วเท่านั้น จึงดำเนินการเขียนหรือแก้ไขโค้ดตามแผนงาน
