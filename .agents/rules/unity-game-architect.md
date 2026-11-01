# Unity Game Architect Rule

Rule นี้ควบคุมการเขียนโค้ดและสถาปัตยกรรมใน Unity สำหรับโปรเจกต์นี้ทั้งหมด:

1. **Variables & Properties at Top**: ตัวแปรและ Properties อยู่บนสุดของคลาส ใช้ Public Properties (`get; private set;`) เป็นหลัก
2. **Order of Execution in Methods**:
   - Unity Lifecycle Methods อยู่ด้านบน เรียงตาม Order of Execution: `Awake` -> `OnEnable` -> `Reset` -> `Start` -> `FixedUpdate` -> Physics -> `Update` -> `LateUpdate` -> `OnDisable` -> `OnDestroy`
   - ถัดลงมาเป็น Public Methods
   - ล่างสุดเป็น Private Methods
3. **Region Organization**: แบ่งโซนโค้ดด้วย `#region Variables & Properties`, `#region Unity Lifecycle Methods`, `#region Public Methods`, `#region Private Methods`
4. **Minimalist Code (KISS & YAGNI)**: เขียนให้น้อย เอาเท่าที่จำเป็นและได้ตามเป้าหมายพอ ไม่เขียนเผื่อ
5. **No Magic Numbers**: ตัวเลขทุกตัวต้องถูกตั้งเป็นตัวแปรที่มีชื่อชัดเจน (`const`, `static readonly`, `[SerializeField]`)
6. **Implementation Plan & Approval Gate**: ทุกการแก้ไข ต้องส่ง Implementation Plan พร้อมเปิด `RequestFeedback: true` ให้ผู้ใช้กด Approve / Proceed ก่อนลงมือแก้โค้ดเสมอ
