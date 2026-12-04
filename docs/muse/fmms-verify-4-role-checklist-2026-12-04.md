# FMMS — Verify 4-Role Separation (Checklist)
วันที่สร้าง: 4 ธ.ค. 2026 · Repo: Oz05-jpg/FMMS-Machine-Monitoring · commit ที่ตรวจ: 829b879
สถานะ: **ยังไม่ verified** — ไฟล์นี้คือแผนเทสต์ ห้ามเคลม 4-role ในการสัมภาษณ์จนกว่าจะติ๊กครบและผ่านทั้งหมด

โหมดทำงาน: โอเทสต์/เขียนเองก่อน → Edith (Claude Code) รีวิว → ปิด ticket ด้วย explain-back
กฎเหล็ก: FMMS = ต้นแบบ ยังไม่ได้ใช้งานจริง · ห้ามเคลม MTTR (ตัวเลขในระบบคือ work-order turnaround)

---

## 1. ผลตรวจโค้ด (static audit — Muse ตรวจจาก repo 4 ธ.ค. 2026)

| จุดตรวจ | โค้ดปัจจุบัน |
|---|---|
| Roles ที่ seed (`Data/DbSeeder.cs`) | Operator, Technician, Supervisor, Manager |
| Demo users | OP001 = Operator · TECH001 = Technician · SUP001 = Supervisor · MGR001 = Manager |
| คนไม่ล็อกอิน | `Program.cs` ตั้ง FallbackPolicy = RequireAuthenticatedUser → ทุกหน้าต้องล็อกอินก่อน (ยกเว้น Account + static assets) |
| Machines Create/Edit/Delete (GET+POST) | `[Authorize(Roles="Supervisor")]` เท่านั้น |
| Machines Index/Details | ไม่มี role เฉพาะ → ทุก role ที่ล็อกอินดูได้ |
| WorkOrders Create (GET+POST) | Operator, Supervisor |
| WorkOrders Edit (GET+POST) | Technician, Supervisor |
| WorkOrders Delete (GET+POST) | Supervisor |
| WorkOrders Index/Details, Dashboard, Home | ทุก role ที่ล็อกอินดูได้ |
| ปุ่มใน View | แก้แล้วโดย PR #2 (merge 27 พ.ย.): WorkOrders Index แสดงลิงก์ตาม role — Create: Operator/Supervisor · Edit: Technician/Supervisor · Delete: Supervisor · Details: ทุกคนที่ล็อกอิน · Machines Index ซ่อนปุ่มให้ non-Supervisor แล้ว |
| Technician ownership | แก้แล้วโดย PR #1 (merge 27 พ.ย.): Technician แก้ได้เฉพาะใบงานของตัวเอง และแก้ได้เฉพาะ Description + ClosedDate |
| ฟิลด์ล็อกในหน้า Edit | แก้แล้วโดย PR #3 (merge 30 พ.ย.): Technician เห็น MachineId / TechnicianId / Urgency แต่แก้ไม่ได้ (Supervisor-only fields) |
| กันลบเครื่องที่มีประวัติ | แก้แล้วโดย PR #4 (merge 30 พ.ย.): DeleteConfirmed ปฏิเสธถ้าเครื่องมีใบงาน / sensor readings / alerts / ตาราง PM — ข้อความใน README เรื่อง cascade delete **เก่ากว่าโค้ดแล้ว ใช้ไม่ได้** |
| **Manager** | **ไม่มี `[Authorize]` ไหนระบุ Manager เลย** — ผลคือ Manager = view-only โดยพฤตินัย (ดูได้ทุกอย่าง แก้/สร้าง/ลบไม่ได้) แต่ไม่ได้แยกจาก role อื่นในฝั่ง "ดู" |

> แก้ไขบันทึก 4 ธ.ค. 2026 (รอบ 2): การตรวจรอบแรกอ่านแค่ `[Authorize]` + README (เวอร์ชัน 11 พ.ย.) เลยพลาดงาน #006 ที่ merge ผ่าน PR #1–#4 วันที่ 27–30 พ.ย. — รายการ "แก้แล้วโดย PR" ด้านบนคือสถานะจริงบน master (HEAD 829b879) ส่วน README ใน repo ยังเก่า: ยังเขียนว่าไม่มี authentication และลบเครื่องเป็น cascade ซึ่งไม่ตรงโค้ดปัจจุบันทั้งสองจุด

### ข้อตัดสินใจก่อนเทสต์ (ต้องล็อก ไม่งั้นตัดสิน pass/fail ไม่ได้)
- [ ] **Manager = view-only (ดู Dashboard/รายงานอย่างเดียว)** — แนะนำ: ตรง requirements.md ("As a Manager, I want to see…") และตรงโค้ดปัจจุบัน ไม่ต้องแก้โค้ดเพิ่ม
- ประโยคสัมภาษณ์หลังผ่าน: "แยก 4 role ครับ — Operator เปิดใบงาน, Technician แก้ใบงานของสายงานตัวเอง, Supervisor ทำได้ทุกอย่างรวมลบและจัดการเครื่องจักร, Manager ดู dashboard/รายงานอย่างเดียว"

---

## 2. Ticket V1 — Anonymous + Operator + Technician (~≤2 ชม.)

วิธีเทสต์: ทุกเคสให้ลอง **2 ทาง** — (ก) กดจากปุ่ม/ลิงก์ในหน้า (ข) พิมพ์ URL ตรง เช่น `/Machines/Create`, `/WorkOrders/Edit/1`, `/WorkOrders/Delete/1`
ผลที่คาด: ✅ = เข้าได้/ทำสำเร็จ · 🚫 = AccessDenied · 🔑 = เด้งไปหน้า Login

| # | ผู้ใช้ | เคส | คาด | ผลจริง | ✓/✗ |
|---|---|---|---|---|---|
| 1 | ไม่ล็อกอิน | เปิด /Dashboard | 🔑 | | |
| 2 | ไม่ล็อกอิน | เปิด /Machines | 🔑 | | |
| 3 | ไม่ล็อกอิน | เปิด /WorkOrders/Create ตรง | 🔑 | | |
| 4 | OP001 | ดู Machines / WorkOrders / Dashboard | ✅ | | |
| 5 | OP001 | WO Create | ✅ | | |
| 6 | OP001 | WO Edit (URL ตรง) | 🚫 | | |
| 7 | OP001 | WO Delete (URL ตรง) | 🚫 | | |
| 8 | OP001 | Machines Create/Edit/Delete (URL ตรง) | 🚫 | | |
| 9 | TECH001 | ดู Machines / WorkOrders / Dashboard | ✅ | | |
| 10 | TECH001 | WO Edit ใบงานที่ assign ให้ตัวเอง | ✅ | | |
| 11 | TECH001 | **WO Edit ใบงานของช่างคนอื่น** | 🚫 โค้ดบังคับ ownership แล้ว (PR #1, 27 พ.ย.) — เคสนี้คือการพิสูจน์ซ้ำตอน runtime ไม่ใช่คำถามเปิดอีกต่อไป | | |
| 12 | TECH001 | WO Create (URL ตรง) | 🚫 | | |
| 13 | TECH001 | WO Delete (URL ตรง) | 🚫 | | |
| 14 | TECH001 | Machines Create/Edit/Delete (URL ตรง) | 🚫 | | |
| 15 | TECH001 | ในหน้า WO Edit: ช่อง MachineId / TechnicianId ถูก disable | ✅ ตามโค้ด View | | |

## 3. Ticket V2 — Supervisor + Manager + ปิดช่องโหว่ (~≤2 ชม.)

| # | ผู้ใช้ | เคส | คาด | ผลจริง | ✓/✗ |
|---|---|---|---|---|---|
| 16 | SUP001 | Machines Create/Edit/Delete | ✅ ทั้งหมด | | |
| 17 | SUP001 | WO Create/Edit/Delete | ✅ ทั้งหมด | | |
| 18 | MGR001 | ดู Dashboard / Machines / WorkOrders (Index+Details) | ✅ | | |
| 19 | MGR001 | WO Create (URL ตรง) | 🚫 | | |
| 20 | MGR001 | WO Edit (URL ตรง) | 🚫 | | |
| 21 | MGR001 | WO Delete (URL ตรง) | 🚫 | | |
| 22 | MGR001 | Machines Create/Edit/Delete (URL ตรง) | 🚫 | | |
| 23 | ทุก role | Logout แล้วกด Back / เปิด URL เดิมตรง | 🔑 | | |
| 24 | OP001 | ยิง POST ตรง (ข้ามหน้า GET) ไป WO Edit/Delete — ให้ Edith ช่วยยิง | 🚫 (โค้ดมี Authorize ที่ POST แล้ว ต้องพิสูจน์) | | |

## 4. เกณฑ์ผ่าน (ครบทุกข้อ = เคลมได้)
- [ ] 24/24 เคส ผลจริง = ผลที่คาด (เคส 11 ยกเว้น: บันทึกผลตามจริงและล็อกคำพูดสัมภาษณ์ให้ตรง)
- [ ] ถ่ายภาพ/จดผล AccessDenied อย่างน้อย 1 ครั้งเป็นหลักฐาน
- [ ] ถ้าเจอเคสหลุด: แก้โค้ดเป็น ticket แยก (1 จุด = 1 ticket ≤2 ชม.) แล้วเทสต์เคสนั้นซ้ำ
- [ ] Explain-back ของโอ (พูดออกเสียง/พิมพ์ 3 ข้อ): ① FallbackPolicy ต่างจาก `[Authorize(Roles=...)]` ยังไง ② ทำไมซ่อนปุ่มใน View อย่างเดียวไม่พอ ต้องกันที่ Controller ③ Manager ในระบบนี้ทำอะไรได้/ไม่ได้

## 5. Prompt ส่ง Edith (copy-paste)
```
Ticket: Verify 4-role separation ของ FMMS
ใช้ checklist: fmms-verify-4-role-checklist-2026-12-04.md (Ticket V1 ก่อน)
กฎ: ผมเทสต์เองทีละเคส คุณช่วยจดผล สรุป pass/fail และถ้าเคสไหนหลุด
ให้เสนอวิธีแก้เป็น ticket แยก ห้ามแก้โค้ดก่อนผมอนุมัติ
Manager ตกลงเป็น view-only ตาม requirements
จบ V1 ให้ถาม explain-back ผม 3 ข้อตามไฟล์
```
