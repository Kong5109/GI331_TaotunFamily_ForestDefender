# Unity Game Architect Guidelines & Coding Standards

โปรเจกต์นี้ใช้มาตรฐานการออกแบบสถาปัตยกรรมและระเบียบการเขียนโค้ดสำหรับ Unity ตามหลัก Game Architect ดังนี้:

---

## 1. กระบวนการ "Grill Me" (Proactive Architectural Interviewing)

เมื่อได้รับคำสั่ง มอบหมายงาน หรือความต้องการออกแบบระบบใหม่:
1. **ห้ามด่วนสรุปหรือเริ่มลงมือทำทันที**
2. **ต้องจัดทำร่าง Implementation Plan ส่งมาพร้อมกับคำถาม Grill Me ทันทีตั้งแต่ก้าวแรก** เพื่อท้าทายสมมติฐานและเจาะลึก 4 ด้าน:
   - **สถาปัตยกรรม & การผูกมัด**: ควรใช้ Event (Observer) หรือ Direct Reference? Data มาจาก ScriptableObject หรือไม่?
   - **ประสิทธิภาพ Mobile**: มีเรื่อง Memory / GC Alloc / Draw Call หรือจำเป็นต้องใช้ Object Pooling ไหม?
   - **Edge Cases**: จัดการกรณี Error, Target หาย, Scene Reload อย่างไร?
   - **ความจำเป็นขั้นต่ำ (YAGNI)**: จำเป็นต้องทำเต็มรูปแบบ หรือทำ Minimal เพื่อให้บรรลุเป้าหมายก่อน?

---

## 2. การจัดระเบียบตัวแปรและโครงสร้างคลาส (Code Structure & Region Ordering)

1. **ตัวแปรและ Properties อยู่บนสุดของคลาสเสมอ**:
   - ใช้ **`[field: SerializeField]` กับ Public Properties** เป็นหลักสำหรับการเปิดให้ปรับค่าใน Inspector และให้ภายนอกเข้าถึงได้แบบ Read-Only (`[field: SerializeField] public float Speed { get; private set; } = 5f;`)
   - Properties ที่เป็น Runtime State ภายในให้ใช้ `public float CurrentHealth { get; private set; }` ตามปกติ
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

## 3. ปรัชญาการเขียนโค้ด (Coding Philosophy)

1. **เขียนโค้ดให้น้อย เอาเท่าที่จำเป็น (Minimalist, KISS & YAGNI)**:
   - เขียนเฉพาะสิ่งที่จำเป็นเพื่อให้บรรลุเป้าหมายตาม Requirement เท่านั้น
   - หลีกเลี่ยง Over-engineering หรือสร้างคลาส/Interface ที่ยังไม่จำเป็นต้องใช้
2. **ห้ามมี Magic Numbers (Zero Magic Numbers)**:
   - ห้ามใส่ตัวเลขที่ไม่มีความหมายชัดเจนลงใน Logic (เช่น `5f`, `100`, `0.5f`)
   - ตัวเลขทุกค่าต้องถูกแปลงเป็น `const`, `static readonly` หรือ Serialized Field ที่มีชื่อสื่อความหมายชัดเจน

---

## 4. สถาปัตยกรรมและ Design Patterns

1. **Object-Oriented Programming (OOP)**:
   - Encapsulation อย่างเข้มงวด ซ่อน state ภายใน
   - ลด Coupling โดยใช้ Event / Observer Pattern แทนการอ้างอิงข้ามคลาสโดยตรง
2. **Singleton Pattern**:
   - ใช้ generic base class หรือจำกัดการใช้งานเท่าที่จำเป็น
3. **Observer Pattern**:
   - ใช้ C# `Action` หรือ `UnityEvent`
   - **สำคัญ**: ทุกครั้งที่ Subscribe event ใน `OnEnable()` ต้อง Unsubscribe ใน `OnDisable()` หรือ `OnDestroy()` เสมอ เพื่อป้องกัน Memory Leak

---

## 5. ขั้นตอนการแก้ไขหรือพัฒนาโค้ด (Mandatory Implementation Workflow)

เมื่อได้รับคำสั่งให้เขียนหรือแก้ไขโค้ดใด ๆ ให้ปฏิบัติตามลำดับขั้นนี้อย่างเคร่งครัด:
1. **Initial Draft Plan & Grill Me (มาคู่กัน)**:
   - จัดทำ **Draft Implementation Plan** ในรูปแบบ Artifact ผ่าน `write_to_file`
   - ตั้งคำถามสัมภาษณ์แบบ **Grill Me** ส่งควบคู่ไปพร้อมกันในรอบเดียวกัน เพื่อเจาะลึกข้อสงสัยและ Edge cases
2. **Update Plan from Answers**:
   - เมื่อผู้ใช้ตอบคำถาม Grill Me แล้ว ให้นำคำตอบมา**ปรับปรุงและอัปเดต Implementation Plan** ให้สมบูรณ์
   - ส่ง Plan ที่อัปเดตแล้วเป็น Artifact โดยกำหนด `RequestFeedback: true`
3. **Strict Approval Gate - No Auto Process**:
   - **ห้ามแตะต้องหรือแก้ไขไฟล์โค้ดใด ๆ ก่อนได้รับอนุมัติโดยเด็ดขาด**
   - **ห้าม Auto Process**: ต้องหยุดรอให้ผู้ใช้ตรวจดูแผนและกดปุ่ม **Proceed / Approve** บน Artifact ด้วยตนเองเท่านั้น
4. **Execution**:
   - ดำเนินการเขียนหรือแก้ไขโค้ดตามแผนงานที่ได้รับการอนุมัติแล้วเท่านั้น


---

## 6. ข้อมูลพื้นฐานและ Game Design Overview ของโปรเจกต์

### ก. ภาพรวมคอนเซปต์เกม (Game Concept)
- **ประเภทเกม**: 2D Top-down Tower Defense พัฒนาบน Unity สำหรับ Mobile
- **เป้าหมายหลัก**: ป้องกันฐาน (Core / House) จาก Enemy ที่เดินมาตาม Lane เดียว (Single-lane)
- **เงื่อนไขชัยชนะ / พ่ายแพ้**:
  - **Victory**: รอดชีวิตจนกว่าเวลานับถอยหลังของเกมจะหมด
  - **Defeat**: เลือดของบ้าน/ฐานกลายเป็น 0 จากการโจมตีของ Enemy
- **ระบบจัดวางป้อม**: Grid-based Placement

### ข. กติกาและลูปการเล่นหลัก (Core Gameplay Loop)
1. **การสุ่มป้อม (Tower Draft)**: สุ่มป้อม 3 ชนิดเพียงครั้งเดียวในตอนเริ่มเกม (Run Start) สำหรับใช้ตลอดทั้งรอบการเล่นนั้น
2. **ระบบ BuffShop (MOBA-Inspired Stat Shop)**:
   - ร้านค้าในรอบการเล่นที่นำไอเดียซื้อไอเทมจากแนว MOBA มาปรับใช้
   - **โฟกัสเฉพาะค่า Stat เท่านั้น** (ไม่มี Skill ติดตัว / Passives)
   - **ขอบเขตของบัฟ (Scope)**: มีผลแบบ Global กับป้อมทุกตัวในเกม (ทั้งป้อมที่มีอยู่เดิมและป้อมที่สร้างใหม่)
   - ฟังก์ชันหลักของร้าน:
     1. ซื้อเพื่อเพิ่มค่า Stat ให้กับป้อมทุกตัว
     2. ซื้อเพื่อเพิ่มอัตราการผลิตเงินต่อวินาที (Gold / Income per second)
3. **ระบบพัฒนาถาวร (Meta Progression)**:
   - เมื่อจบเกม (Game Over หรือ Victory) ผู้เล่นจะได้รับ **Gem**
   - นำ Gem มาอัปเกรด **Level ของป้อม** เพื่อเพิ่ม **Base Damage** อย่างถาวรข้ามรอบการเล่น
   - **ระบบบันทึกข้อมูล (Persistence)**: ใช้ Save File รูปแบบ **JSON** บันทึกใน Local Storage (`Application.persistentDataPath`)

### ค. สถิติและค่าพลัง (Stats Definition)
- **สถิติของป้อม (Tower Stats)**:
  - `Dmg` (Base Damage): พลังโจมตีพื้นฐาน
  - `Range`: ระยะการตรวจจับและระยะยิงเป้าหมาย
  - `Rate` (Attack Rate): ความถี่/อัตราการโจมตี
  - `CriRate` (Critical Strike Chance): โอกาสติดคริติคอล (%)
  - `CriDmg` (Critical Damage Multiplier): ตัวคูณความเสียหายเมื่อติดคริติคอล (%)
- **สถิติของศัตรู (Enemy Stats)**:
  - `HP` (Health Points): พลังชีวิตหลัก
  - `Armor`: เกราะป้องกัน ทำหน้าที่เสมือนเลือดชั้นแรก (Secondary HP / Shield) ที่รับดาเมจก่อน HP
    - **กฎสำคัญ**: การโจมตีใส่เป้าหมายที่มีเกราะ (Armor > 0) **จะไม่สามารถติดคริติคอลได้** (คริติคอลจะทำงานได้เมื่อยิงเข้า HP โดยตรงเท่านั้น)
  - `Speed`: ความเร็วในการเคลื่อนที่ไปตาม Lane
  - `Attack`: ดาเมจที่ทำต่อบ้าน/ฐานเมื่อศัตรูเดินทางไปถึง


