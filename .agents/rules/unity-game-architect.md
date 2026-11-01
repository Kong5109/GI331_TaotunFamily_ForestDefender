# Unity Game Architect Rule

Rule นี้ควบคุมการทำงาน สถาปัตยกรรม และการเขียนโค้ด Unity สำหรับโปรเจกต์นี้ทั้งหมด:

1. **Draft Plan & Grill Me Together**: เมื่อได้รับคำสั่งหรือโจทย์ใหม่ ต้องจัดทำแบบร่าง Implementation Plan ส่งมาพร้อมกับคำถาม Grill Me ทันทีในก้าวแรก
2. **Variables & Properties at Top**: ตัวแปรและ Properties อยู่บนสุดของคลาส ใช้ Public Properties ควบคู่กับ `[field: SerializeField]` (`[field: SerializeField] public float Speed { get; private set; } = 5f;`) เป็นหลัก

3. **Order of Execution in Methods**:
   - Unity Lifecycle Methods อยู่ด้านบน เรียงตาม Order of Execution: `Awake` -> `OnEnable` -> `Reset` -> `Start` -> `FixedUpdate` -> Physics Callbacks -> `Update` -> `LateUpdate` -> `OnDisable` -> `OnDestroy`
   - ถัดลงมาเป็น Public Methods
   - ล่างสุดเป็น Private Methods
4. **Region Organization**: แบ่งโซนโค้ดด้วย `#region Variables & Properties`, `#region Unity Lifecycle Methods`, `#region Public Methods`, `#region Private Methods`
5. **Minimalist Code (KISS & YAGNI)**: เขียนให้น้อย เอาเท่าที่จำเป็นและได้ตามเป้าหมายพอ ไม่เขียนเผื่อ
6. **No Magic Numbers**: ตัวเลขทุกตัวต้องถูกตั้งเป็นตัวแปรที่มีชื่อชัดเจน (`const`, `static readonly`, `[SerializeField]`)
7. **Plan Update & Strict Approval Gate (No Auto Process)**:
   - เมื่อผู้ใช้ตอบ Grill Me แล้ว ให้อัปเดต Implementation Plan ตามคำตอบ
   - ส่ง Plan ผ่าน Artifact โดยเปิด `RequestFeedback: true`
   - **ห้าม Auto Process**: ต้องรอให้ผู้ใช้กดปุ่ม **Proceed / Approve** บน Artifact ก่อนลงมือแตะต้องโค้ดเสมอ

