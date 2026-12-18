using FMMSMachineMonitoring.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FMMSMachineMonitoring.Controllers
{
    [Authorize]
    public class AlertsController : Controller
    {
        private readonly AppDbContext _context;

        public AlertsController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            return View(await _context.Alerts
                .Include(a => a.Machine)
                .OrderBy(a => a.ClearedAt != null) //alert ปิดแล้วหรือยัง (ยังไม่ปิดให้แสดงก่อน)
                .ThenByDescending(a => a.Severity) //เรียงตามความรุนแรง (Severity) จากมากไปน้อย
                .ThenByDescending(a => a.DetectedAt) //เรียงตามวันที่ตรวจพบ (DetectedAt) จากใหม่ไปเก่า
                .ToListAsync());

        }
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }
            var alert = await _context.Alerts
                .Include(a => a.Machine)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (alert == null)
            {
                return NotFound();
            }

            // ดึงใบของ alert นี้ + ถ้า alert ยังไม่ปิด ให้ดึงใบที่ยังไม่ปิดของเครื่อง+ช่องเดียวกันด้วย
            var workOrders = await _context.WorkOrders
               .Include(w => w.Technician)
               .Where(w => w.AlertId == alert.Id || (alert.ClearedAt == null
               && w.ClosedDate == null
               && w.Alert != null
               && w.Alert.MachineId == alert.MachineId
               && w.Alert.Channel == alert.Channel))
               .ToListAsync();
            ViewData["WorkOrders"] = workOrders;
            return View(alert);
        }
    }
}
