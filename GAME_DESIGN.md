# Game Design Document (GDD) - Mobile Tower Defense

## 1. ภาพรวมโปรเจกต์ (Game Concept)
- **แพลตฟอร์ม**: Mobile (Unity 2D)
- **มุมมอง**: 2D Top-down
- **ประเภท**: Tower Defense ผสมผสานระบบซื้อ Stat สไตล์ MOBA (BuffShop) และ Meta Progression
- **วัตถุประสงค์**: ป้องกันบ้าน/ฐาน (Core / House) จาก Enemy ที่เคลื่อนที่มาตาม Lane เดียว (Single-lane) จนกระทั่งเวลานับถอยหลังหมดลง

---

## 2. ลูปการเล่นหลัก (Core Gameplay Loop)

```mermaid
flowchart LR
    A[เริ่มรอบการเล่น] --> B[สุ่มป้อม 3 ชนิด]
    B --> C[วางป้อมบน Grid]
    C --> D[ต่อสู้กับ Enemy ตาม Lane]
    D --> E[สะสม Gold / ซื้อ BuffShop]
    E --> D
    D --> F{เวลาหมด หรือ บ้านแตก?}
    F -- เวลาหมด --> G[Victory!]
    F -- บ้านเลือดหมด --> H[Defeat!]
    G --> I[รับ Gem]
    H --> I[รับ Gem]
    I --> J[Meta Progression: อัปเกรด Base Damage ป้อม]
```

### รายละเอียดระบบหลัก:
1. **Tower Draft**: สุ่มป้อม 3 ชนิดเพียงครั้งเดียวเมื่อเริ่มเกม (Run Start) สำหรับใช้ตลอดทั้งรอบ
2. **Grid Placement**: การวางป้อมจะลงบน Grid ช่องตารางที่กำหนดไว้ข้างทางเดิน
3. **BuffShop (MOBA-Inspired Stat Shop)**:
   - ซื้อ Stat บัฟให้กับป้อมโดยตรง (ไม่มี Passive Skills เพื่อรักษาความเรียบง่ายและประสิทธิภาพ)
   - **ขอบเขตผลลัพธ์ (Scope)**: มีผลแบบ Global ต่อป้อมทุกตัวในเกม (รวมทั้งตัวที่สร้างไว้ก่อนและตัวที่สร้างใหม่)
   - ซื้ออัปเกรดเพิ่มอัตราเงินที่ได้รับต่อวินาที (Gold / Sec Income)
4. **Win / Lose Condition**:
   - **Win**: เอาชีวิตรอดจนกว่าเวลาจะหมด (Time Survival)
   - **Lose**: เลือดของบ้าน/ฐานหมดลง
5. **Meta Progression**:
   - สกุลเงินถาวร: **Gem** ได้รับเมื่อจบเกม
   - นำ Gem มาอัปเกรด Level ของป้อม เพื่อเพิ่ม **Base Damage** ถาวร
   - **Data Persistence**: บันทึกข้อมูล Gem และ Level ป้อมลงในไฟล์ Save แบบ **JSON** (`Application.persistentDataPath`)

---

## 3. นิยามสถิติและค่าพลัง (Stats System)

### ป้อม (Tower Stats)
| ค่า Stat | ชื่อเต็ม | ความหมาย |
| :--- | :--- | :--- |
| `Dmg` | Damage | พลังโจมตีพื้นฐาน (เพิ่มขึ้นตาม Level ผ่าน Gem) |
| `Range` | Attack Range | ระยะรัศมีการตรวจจับและยิงของป้อม |
| `Rate` | Attack Rate | ความถี่ในการโจมตี (จำนวนครั้งต่อวินาที หรือ Delay ระหว่างการยิง) |
| `CriRate` | Critical Rate | โอกาสโจมตีติดคริติคอล (%) |
| `CriDmg` | Critical Damage | ตัวคูณความเสียหายเมื่อติดคริติคอล (%) |

### ศัตรู (Enemy Stats)
| ค่า Stat | ชื่อเต็ม | ความหมาย |
| :--- | :--- | :--- |
| `HP` | Health Points | พลังชีวิตหลักของศัตรู |
| `Armor` | Armor | เสมือนเลือดก้อนแรก (Secondary HP / Shield) รับดาเมจก่อน HP<br>• **กฎสำคัญ**: การโจมตียังไม่สามารถติด Critical ได้หากศัตรูยังมี Armor อยู่ (> 0)<br>• จะติด Critical ได้เมื่อยิงเข้า HP โดยตรงเท่านั้น (เมื่อ Armor หมด) |
| `Speed` | Movement Speed | ความเร็วในการเดินตาม Waypoint / Lane |
| `Attack` | Base Damage | ดาเมจที่หักเลือดบ้านเมื่อศัตรูเดินทางไปถึงจุดหมาย |

---

## 4. แผนโครงสร้างสถาปัตยกรรม (Architectural Overview)

- **ScriptableObject Data-Driven**:
  - `TowerDataSO`: เก็บค่า Stat ตั้งต้นของป้อมแต่ละแบบ
  - `EnemyDataSO`: เก็บค่า Stat ตั้งต้นของศัตรู
  - `BuffItemSO`: เก็บข้อมูล Stat ที่ BuffShop จำหน่าย
- **Observer Pattern (Event-Driven)**:
  - Event แจ้งเตือนเมื่อ Enemy ตาย, เวลาอัปเดต, เลือดบ้านลด, ซื้อบัฟสำเร็จ
- **Global Buff Management**:
  - บริหารจัดการ Modifiers ของ Stat แบบ Global ช่วยลดภาระไม่ต้อง iterate อัปเดตทีละป้อม (O(1) lookup & apply)
- **JSON Save/Load Service**:
  - จัดการ Serialization และ Deserialization ข้อมูล Meta Progression (Gem, Tower Levels) ผ่าน JSON
- **Object Pooling**:
  - แนะนำอย่างยิ่งสำหรับ Enemy, Projectile, และ Damage Text เพื่อลด GC Alloc บน Mobile
