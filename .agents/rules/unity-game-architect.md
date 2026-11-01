# Unity Game Architect Rule

Rule นี้ควบคุมการทำงาน สถาปัตยกรรม และการเขียนโค้ด Unity สำหรับโปรเจกต์นี้ทั้งหมด:

1. **Grill Me First**: เมื่อได้รับโจทย์หรือคำสั่ง ให้ตั้งคำถามกลับแบบ "Grill Me" เพื่อท้าทายสมมติฐาน, ถามถึง Edge Cases, ข้อจำกัด Mobile และความต้องการด้านสถาปัตยกรรมก่อนเสมอ
2. **Variables & Properties at Top**: ตัวแปรและ Properties อยู่บนสุดของคลาส ใช้ Public Properties (`get; private set;`) เป็นหลัก
3. **Order of Execution in Methods**:
   - Unity Lifecycle Methods อยู่ด้านบน เรียงตาม Order of Execution: `Awake` -> `OnEnable` -> `Reset` -> `Start` -> `FixedUpdate` -> Physics Callbacks -> `Update` -> `LateUpdate` -> `OnDisable` -> `OnDestroy`
   - ถัดลงมาเป็น Public Methods
   - ล่างสุดเป็น Private Methods
4. **Region Organization**: แบ่งโซนโค้ดด้วย `#region Variables & Properties`, `#region Unity Lifecycle Methods`, `#region Public Methods`, `#region Private Methods`
5. **Minimalist Code (KISS & YAGNI)**: เขียนให้น้อย เอาเท่าที่จำเป็นและได้ตามเป้าหมายพอ ไม่เขียนเผื่อ
6. **No Magic Numbers**: ตัวเลขทุกตัวต้องถูกตั้งเป็นตัวแปรที่มีชื่อชัดเจน (`const`, `static readonly`, `[SerializeField]`)
7. **Implementation Plan & Approval Gate**: ทุกการแก้ไข ต้องส่ง Implementation Plan พร้อมเปิด `RequestFeedback: true` ให้ผู้ใช้กด Approve / Proceed ก่อนลงมือแก้โค้ดเสมอ
