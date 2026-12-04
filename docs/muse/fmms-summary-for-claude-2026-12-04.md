# FMMS — สรุปส่งต่อ Claude/Edith (4 ธ.ค. 2026)

จากเซสชันรีวิวกับ Muse (Muse) วันนี้ ใช้ไฟล์นี้เป็นบริบทตั้งต้น ไม่ต้องตรวจ repo ซ้ำในประเด็นที่ยืนยันแล้วด้านล่าง

## กฎเหล็ก (ห้ามพลาด)
- FMMS = **ต้นแบบ ยังไม่ได้ใช้งานจริง** เสมอ · **ห้ามเคลม MTTR** — ตัวเลขในระบบคือ work-order turnaround (เปิด→ปิด รวมเวลารอ)
- โอเขียนโค้ดเองทุกขั้น (write-himself-first) คุณเป็นไกด์/รีวิว · 1 ticket ≤2 ชม. · 1 ticket = 1 branch = 1 PR · ทุก ticket ปิดด้วย explain-back ของโอ
- เส้นตายปิดโปรเจกต์ 30 เม.ย. 2027 · เป้า deploy + demo video ม.ค. 2027 · สมัครงาน มิ.ย.–ก.ค. 2027

## 1. สถานะ repo ที่ยืนยันแล้ว (ตรวจจาก GitHub 4 ธ.ค. 2026)
- **master** = branch หลัก/เดียวที่ merge แล้ว, HEAD `829b879` (30 พ.ย.)
- **Ticket #006 ปิดครบแล้วบน master** ผ่าน PR #1–#4:
  - PR #1: Technician แก้ได้เฉพาะใบงานของตัวเอง (แก้ได้เฉพาะ Description + ClosedDate)
  - PR #2: ลิงก์ WorkOrders แสดงตาม role (Create: Operator/Supervisor · Edit: Technician/Supervisor · Delete: Supervisor · Details: ทุกคนที่ล็อกอิน)
  - PR #3: หน้า Edit ล็อกฟิลด์ Supervisor-only (Technician เห็น MachineId/TechnicianId/Urgency แบบแก้ไม่ได้)
  - PR #4: กันลบเครื่องที่มีประวัติ (ใบงาน/readings/alerts/ตาราง PM)
  - ฐานจาก 16–23 พ.ย.: Identity + seed 4 role (OP001/TECH001/SUP001/MGR001), FallbackPolicy ล็อกทั้งแอป, AccessDenied, Machines แก้ได้เฉพาะ Supervisor
- **Branch `feat/006-seed-data` ยังไม่ merge / ยังไม่เปิด PR** — 4 commit บน master:
  - 1 ธ.ค. `caaf02b`: seed เครื่อง demo 3 เครื่องตอน startup
  - 2 ธ.ค. `5b4aada`: seed ช่าง 3 คน + PM schedule 2 รายการ (CP-001 ทุก 7 วัน, EX-002 ทุก 15 วัน, idempotent by Name) + **comment ปิด SensorSimulationService** เพราะ Warning rule สร้างใบงาน ~23 ใบ/ชม.
  - 2 ธ.ค. `9ed3000`: README อัปเดตเรื่อง seed + เพิ่ม README.th.md — **แต่อัปเดตแค่บางส่วน** (ดูข้อ 4)
  - 3 ธ.ค. `020ba6d` (ล่าสุด): เลือก Technician จาก dropdown ในหน้า Create ใบงาน

## 2. งานที่โอจะทำกับคุณต่อ: Verify 4-role
- Checklist พร้อมใช้: `fmms-verify-4-role-checklist-2026-12-04.md` (โฟลเดอร์เดียวกับไฟล์นี้) — 24 เคส แบ่ง V1 (Anonymous/Operator/Technician) + V2 (Supervisor/Manager/ยิง URL+POST ตรง)
- เคส Technician แก้งานคนอื่น: โค้ดบังคับ ownership แล้ว (PR #1) → คาดว่าถูกปฏิเสธ เหลือพิสูจน์ตอน runtime
- **ข้อเสนอที่รอโอยืนยัน: Manager = view-only** (ดู Dashboard/รายงานอย่างเดียว) — ตรง requirements และตรงโค้ดปัจจุบัน (Manager ไม่มี [Authorize] เฉพาะที่ไหนเลย เป็น view-only โดยพฤตินัย) ถ้าโอไม่ล็อกข้อนี้ จะตัดสิน pass/fail ของ Manager ไม่ได้
- ผ่านครบ 24 เคส = เคลม 4-role ในการสัมภาษณ์ได้ ก่อนหน้านั้นห้ามเคลม

## 3. การตัดสินใจวันนี้ (โอเห็นชอบแล้วในเซสชัน)
1. **อะไหล่ (Spare Parts):** V1 ทำแค่ **ฟิลด์สาเหตุ + อะไหล่ที่ใช้ ตอนปิดใบงาน** · โมดูลสต็อกเต็มรูปแบบ = V2 หลัง deploy
2. **รายการผลผลิต / MES / OEE: ไม่ทำ** — ไม่ปรับ UI รอ, ไม่สร้างตารางเผื่อ · เตรียมแค่ (ก) รักษา Machine Code เป็น key เชื่อมระบบ ห้ามซ้ำ/ห้ามเปลี่ยน format (ข) ย่อหน้า Deferred ในเอกสารเรื่อง future integration ผ่าน Machine Code + API · เหตุผลสัมภาษณ์: OEE = Availability × Performance × Quality, สองตัวหลังอยู่ MES/QC และ turnaround ของเรารวมเวลารอ ไม่ใช่เวลาหยุดเครื่องจริงจาก PLC — เอามาคิด OEE = ตัวเลขเพี้ยน

## 4. ช่องว่าง workflow ที่ยังจริงอยู่ (ตรวจจากโค้ด/model โดยตรง ไม่ใช่อ่าน README)
คะแนน workflow ปัจจุบันที่ประเมิน: **3.5/5** — โครงดี (sensor → alert → auto WO, PM auto/reschedule ครบวงจร) แต่ขาดขั้นกลาง:
1. **ไม่มีฟิลด์ Status ใน WorkOrder** — มีแค่ CreatedDate/ClosedDate = เปิด/ปิด 2 สถานะ · แบบที่ออกแบบ = 4 ขั้น (ตรวจพบ → Supervisor มอบหมาย → Technician ซ่อม → ปิด)
2. **ปิดงานไม่มีสาเหตุ/อะไหล่** (คือข้อตัดสินใจ 3.1 ด้านบน)
3. **Alert defect (มีหลักฐานรันจริง):** Warning ที่ไต่ขึ้น Critical ไม่สร้างใบงาน + Warning สร้างใบงานง่ายเกิน (~23 ใบ/ชม. จนต้องปิด simulation) · ยังไม่มีหน้า Alerts ให้กดรับทราบ/เคลียร์
4. **เวลาเชื่อไม่ได้เต็มที่:** ClosedDate ผู้ใช้กรอกเอง, timestamp ปน local/UTC → ตัวเลข turnaround แก้ย้อนหลังได้ · ทางแก้: server stamp เอง + เพิ่ม StartedDate ตอนเริ่มซ่อม (แยกเวลารอ vs เวลาซ่อม)
5. สถานะเครื่อง (Running/Down/Under Maintenance) แก้มือแยก ไม่ผูกกับใบงาน — เปิดงานซ่อมแล้วเครื่องยังโชวว์ Running ได้
6. PM ยังไม่มี UI จัดการรอบ (แต่ seed ข้อมูลเริ่มต้นมีแล้วบน branch seed-data)
- **ที่เคยถูกวิจารณ์แต่แก้เสร็จแล้ว ห้ามหยิบมาเป็นงานซ้ำ:** ลบเครื่อง cascade (PR #4), ปุ่มไม่ซ่อนตาม role (PR #2), Technician แก้งานคนอื่น (PR #1)

## 5. README — เร่งด่วนกว่าที่คิด
- บน master: README เวอร์ชัน 11 พ.ย. เขียนว่า "ไม่มี authentication" + "ลบเครื่องเป็น cascade" — ขัดโค้ดปัจจุบันทั้งคู่
- บน branch seed-data อัปเดตแล้วบางส่วน (How to run, demo accounts, README.th.md) แต่ **ตาราง Feature status ยังผิดเหมือนเดิม** — merge branch อย่างเดียวไม่พอ ต้องมี ticket แยกแก้ตาราง status + Known limitations ให้ตรงโค้ด (รวมถอดข้อความ cascade และ no-auth)

## 6. คิวงานที่เหลือ + ลำดับแนะนำ
1. Verify 4-role (V1/V2 ตาม checklist) — กำลังจะเริ่ม
2. PR/merge branch `feat/006-seed-data` เข้า master — **รอโอตัดสินใจ**
3. Workflow bundle: Status 4–5 ขั้น (รวม On Hold = รออะไหล่ ถ้าไม่ซับซ้อนเกิน) + ขั้น assign + ฟิลด์สาเหตุ/อะไหล่ตอนปิด + server timestamp/StartedDate — ประเมินเดิม +6–10 ชม. **ทำ migration รอบเดียว** (แตะ model ชุดเดียวกัน)
4. แก้ Alert defect + หน้า Alerts (ผูกแผน #007 เดิม) — **รอโอตัดสินใจเรื่อง sensor simulation: แก้ Warning rule แล้วเปิดกลับ vs ปิดไว้เพื่อเดโมนิ่ง** (กระทบ demo video โดยตรง)
5. README status table ให้ตรงโค้ด
6. MTBF → Testing (xUnit) → Deploy + demo video

## 7. ข้อเสนอ UI (ไฟล์แยก — เป็นข้อเสนอ ไม่ใช่คำสั่ง)
รีวิว UI mockup v4 เทียบโค้ดจริงเสร็จวันนี้: `fmms-ui-proposal-for-claude-2026-12-04.md` (โฟลเดอร์เดียวกัน) — สาระหลัก: (U1) แก้โครง shell เป็น sidebar + ตัด Privacy + เปลี่ยนแบรนด์ เป็น ticket ที่คุ้มสุด, (U2) Dashboard เติม KPI พร้อมสูตร ห้ามใช้ป้าย MTTR, (U3) หน้า Work Orders ทำพร้อม workflow bundle ไม่แยกก่อน, (U4) ล็อกกฎภาษา TH หลัก/EN ศัพท์สถานะ · ไม่ทำ Board/Calendar, Notifications, Parts, Technicians, Reports ใน V1 (mockup ติดป้าย Later เอง) · mockup มีจุดต้องแก้ก่อนใช้โชว์สัมภาษณ์: About เขียน PostgreSQL/.NET 8 (ของจริง SQL Server/.NET 10), ข้อมูล Closed=0 ขัดกันเอง, Health % ไม่มีสูตร

## 8. คำถามเปิดที่รอโอตอบคืนนี้
1. Manager = view-only ล็อกตามข้อเสนอหรือไม่
2. Branch seed-data เปิด PR merge เลยหรือไม่
3. Sensor simulation: แก้ rule แล้วเปิดกลับ หรือปิดไว้ก่อน
4. เริ่ม Verify V1 ก่อน หรือเริ่ม workflow bundle ก่อน (ข้อเสนอ Muse: Verify ก่อน เพราะสั้นและปลดล็อกคำเคลมสัมภาษณ์)
