
using FMMSMachineMonitoring.Data;
using FMMSMachineMonitoring.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;


[Authorize]
public class MachinesController : Controller
{
    private readonly AppDbContext _context;

    public MachinesController(AppDbContext context)
    {
        _context = context;
    }

    // GET: MACHINES
    public async Task<IActionResult> Index()
    {
        return View(await _context.Machines.ToListAsync());
    }

    // GET: MACHINES/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var machine = await _context.Machines
            .FirstOrDefaultAsync(m => m.Id == id);
        if (machine == null)
        {
            return NotFound();
        }

        return View(machine);
    }

    // GET: MACHINES/Create
    [Authorize(Roles = "Supervisor")]
    public IActionResult Create()
    {
        return View();
    }

    // POST: MACHINES/Create
    [Authorize(Roles = "Supervisor")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,Code,Name,Model,Location,InstallDate,Status")] Machine machine)
    {
        if (ModelState.IsValid)
        {
            //DbUpdateException
            try
            {
                _context.Add(machine);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException)
            {
                // Log the exception (ex) if needed
                ModelState.AddModelError("Code", "รหัสเครื่องนี้มีอยู่แล้ว");
            }
        }
        return View(machine);
    }

    // GET: MACHINES/Edit
    [Authorize(Roles = "Supervisor")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var machine = await _context.Machines.FindAsync(id);
        if (machine == null)
        {
            return NotFound();
        }
        return View(machine);
    }

    // POST: MACHINES/Edit
    [Authorize(Roles = "Supervisor")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int? id, [Bind("Id,Code,Name,Model,Location,InstallDate,Status")] Machine machine)
    {
        if (id != machine.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(machine);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!MachineExists(machine.Id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(Index));
        }
        return View(machine);
    }

    // GET: MACHINES/Delete
    [Authorize(Roles = "Supervisor")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var machine = await _context.Machines
            .FirstOrDefaultAsync(m => m.Id == id);
        if (machine == null)
        {
            return NotFound();
        }

        return View(machine);
    }

    // POST: MACHINES/Delete
    [Authorize(Roles = "Supervisor")]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        var machine = await _context.Machines.FindAsync(id);

        //ดูว่ามี WorkOrder, SensorReading, Alert หรือ MaintenanceSchedule ที่เกี่ยวข้องกับเครื่องนี้หรือไม่
        var hasHistory = await _context.WorkOrders.AnyAsync(wo => wo.MachineId == id)
            || await _context.SensorReadings.AnyAsync(sr => sr.MachineId == id)
            || await _context.Alerts.AnyAsync(al => al.MachineId == id)
            || await _context.MaintenanceSchedules.AnyAsync(ms => ms.MachineId == id);
        //ถ้ามีประวัติการใช้งาน ให้แสดงข้อความแจ้งเตือนและไม่ลบเครื่อง
        if (machine != null && hasHistory)
        {
            ModelState.AddModelError(string.Empty, "Cannot delete machine because it has usage history.");
            return View("Delete", machine);
        }
        //กรณีไม่มี WorkOrder, SensorReading, Alert หรือ MaintenanceSchedule ให้ลบเครื่องได้
        if (machine != null)
        {
            _context.Machines.Remove(machine);
        }

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private bool MachineExists(int? id)
    {
        return _context.Machines.Any(e => e.Id == id);
    }
}
