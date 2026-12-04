# FMMS — ข้อเสนอ UI ส่ง Claude/Edith (4 ธ.ค. 2026)

สถานะ: **ข้อเสนอจากรีวิวของ Muse (Muse) — ยังไม่ใช่คำสั่ง** ให้คุณชั่งน้ำหนัก แตกเป็น ticket ≤2 ชม. และเสนอกลับให้โออนุมัติก่อนเริ่มทำ ห้าม implement ก่อนได้รับอนุมัติ
อ้างอิง: mockup "MMS Live Demo v4" (Claude artifact, ตรวจครบ 7 หน้า 4 ธ.ค.) เทียบ UI จริงใน repo master (HEAD 829b879) + branch feat/006-seed-data

## ผลรีวิวโดยสรุป (คะแนน)
- ภาษาดีไซน์ของ mockup: 4/5 — โทนเขียว sage/เขียวเข้ม, การ์ดขาว, ป้ายสถานะจุดสี+ข้อความ สม่ำเสมอระดับ enterprise
- โครงข้อมูล + role-based UX (โดยเฉพาะ mobile 4 role): 4.5/5
- ความสอดคล้องของข้อมูลใน mockup: 2.5/5 — มีจุดขัดกันเอง (ดูข้อ 3)
- โค้ดจริงทำตามแบบแล้ว: 2/5 — มี design tokens (mms-tokens.css) + ฟอนต์ Google Sans/IBM Plex Sans Thai + การ์ด/badge บางส่วนแล้ว แต่โครงหลักยังเป็น Bootstrap scaffold

## 1. ข้อเสนอทำ (เรียงตามความคุ้ม)
### U1 — แก้โครง shell ของแอปจริง (~1 ticket, คุ้มสุด)
- เปลี่ยน navbar บนแบบ scaffold เป็น sidebar ซ้าย + top bar ตาม mockup (โลโก้, เมนู Dashboard / Machines / Work Orders, การ์ดผู้ใช้ + ออกจากระบบ)
- ตัดลิงก์ **Privacy** ของ template ออก, เปลี่ยนแบรนด์จาก "FMMSMachineMonitoring" เป็นชื่อระบบ (MMS/FMMS)
- ใช้ mms-tokens.css ที่มีอยู่แล้ว ไม่ตั้งระบบสีใหม่
- เหตุผล: งานเดียวเปลี่ยนภาพรวมจาก "โปรเจกต์เรียน" เป็น "ระบบโรงงาน" โดยไม่แตะ logic เลย

### U2 — Dashboard เติมตาม mockup เฉพาะส่วน V1
- KPI row พร้อม **สูตรกำกับใต้ตัวเลข** ตาม Change List ของ mockup: turnaround/lead time และ MTBF (เมื่อทำ MTBF แล้ว) — **ห้ามใช้ป้าย MTTR** และใช้กฎ "ข้อมูลน้อยกว่า 3 รายการ = ขึ้น 'ข้อมูลไม่พอ' แทน 0"
- การ์ดเครื่องเสียซ้ำบ่อยสุด + ตารางงานเลยกำหนด (Due/overdue)
- ไม่ทำ: Availability %, PM compliance, ภาระงานช่าง, quick actions (mockup ติดป้าย Later เอง)

### U3 — หน้า Work Orders ทำพร้อม workflow bundle เท่านั้น (ไม่แยกก่อน)
- คอลัมน์ Status / SLA-Due / ผู้รับงาน และหน้ารายละเอียดที่มีประวัติสถานะ — ทั้งหมดขึ้นกับฟิลด์จาก workflow bundle (Status 4 สถานะ, StartedDate, assign) ให้แตก ticket เป็นชุดเดียวกัน ใช้ migration รอบเดียว

### U4 — ล็อกกฎภาษา UI
- ข้อเสนอ: UI หลักภาษาไทย (ผู้ใช้จริง = ช่าง/หัวหน้างานไทย), ศัพท์สถานะ/เทคนิคคงอังกฤษ — ตอนนี้โค้ดจริงปน EN/TH ไม่มีกฎ (หัวข้ออังกฤษ, บางการ์ดไทย) ให้คุณเสนอจุดที่ต้องแก้เป็นรายการ

## 2. ข้อเสนอ "ไม่ทำ" ใน V1 (ตัว mockup เองก็ติดป้าย Later)
- Board/Calendar ของใบงาน, หน้า Notifications, Spare Parts, Technicians, Reports แยกหน้า, PM UI เต็มรูปแบบ, dark mode, รูปภาพ/checklist ในใบงาน
- ห้ามให้หน้าตา mockup ลาก scope โค้ด — mockup คือดีไซน์เป้าหมาย ไม่ใช่ backlog

## 3. จุดที่ต้องแก้ในตัว mockup ถ้าจะใช้โชว์ตอนสัมภาษณ์
1. หน้า About เขียน Database = PostgreSQL, API = .NET 8 — ของจริง SQL Server + .NET 10 ต้องแก้หรือห้ามโชว์หน้านี้
2. ข้อมูลขัดกัน: ใบงาน 38 ใบแต่ Closed = 0 ทุกหน้า, Open เกิน Created ในตารางราย Line, mobile บอกเครื่อง 11/11 "ต้องดูแล" แต่ web บอก Running 7, ปฏิทินใบงานกองวันเดียว, หน้า Manager เขียน English only แต่เนื้อหาไทย
3. Health % ของเครื่องไม่มีสูตรรองรับ — ถ้าตอบไม่ได้ว่าคิดจากอะไร ให้ถอดออกจาก mockup ก่อนโชว์ (บทเรียนเดียวกับ MTTR)
4. Settings ใน mockup มี 5 role (มี Admin) แอปจริงมี 4 role — ต้อง align

## 4. การตัดสินใจใน Change List ของ mockup ที่ให้ยึดเป็นหลัก (อย่าเปิดประเด็นซ้ำ)
- สถานะใบงาน 4 สถานะ: Open / In Progress / Closed / Cancelled · "Assigned" เป็นป้าย ไม่ใช่สถานะ · Waiting Parts กับ QC Verify = Later
- สถานะเครื่องตามใบงาน: เริ่มงาน → Under Maintenance, ปิดงาน → Running (โค้ดจริงยังไม่ทำ — อยู่ใน workflow bundle)
- Urgency ชื่อชุดเดียว: Low / Medium / High / Urgent
- KPI: หน้าต่าง 30 วัน, ต้องมีตัวอย่าง ≥3 ไม่งั้นขึ้น "ข้อมูลไม่พอ"

## 5. คำถามให้คุณตอบกลับโอ (พร้อมข้อเสนอ ticket)
1. U1 (sidebar shell) แตกเป็น ticket กี่ใบ ใบละอะไรบ้าง ทำก่อนหรือหลัง Verify 4-role
2. U2 ทำได้แค่ไหนโดยไม่ต้องรอ MTBF/workflow bundle
3. กฎภาษา U4: รายการจุดที่ต้องแก้ใน Views ปัจจุบันมีกี่จุด
4. ข้อ 3 (แก้ mockup) อันไหนแก้ใน artifact ต้นฉบับได้ อันไหนควรปล่อยและใช้วิธีพูดชี้แจงแทน
