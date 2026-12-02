using FMMSMachineMonitoring.Models;
using FMMSMachineMonitoring.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FMMSMachineMonitoring.Data
{
    public static class DbSeeder
    {
        //seed user และ role สำหรับการทดสอบ
        public static async Task SeedUsers(IServiceProvider service)
        {
            var roleManager = service.GetRequiredService<RoleManager<IdentityRole>>();
            string[] roles = { "Operator", "Technician", "Supervisor", "Manager" };

            foreach (var role in roles)
            {
                //ถามว่า role นี้มีอยู่ในฐานข้อมูลหรือไม่ ถ้าไม่มีให้สร้าง role ใหม่
                if (!await roleManager.RoleExistsAsync(role))
                {
                    //สร้าง role ใหม่
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            //seed user สำหรับการทดสอบ
            var userManager = service.GetRequiredService<UserManager<IdentityUser>>();

            var demoUsers = new[]
            {
            (UserName: "OP001",   Role: "Operator"),
            (UserName: "TECH001", Role: "Technician"),
            (UserName: "SUP001",  Role: "Supervisor"),
            (UserName: "MGR001",  Role: "Manager"),
            };

            foreach (var item in demoUsers)
            {
                //ถามว่า user นี้มีอยู่ในฐานข้อมูลหรือไม่ ถ้าไม่มีให้สร้าง user ใหม่
                if (await userManager.FindByNameAsync(item.UserName) == null)
                {
                    var user = new IdentityUser { UserName = item.UserName };
                    var created = await userManager.CreateAsync(user, "Password123!"); //รหัสผ่านเริ่มต้นสำหรับผู้ใช้ทดสอบ
                    if (created.Succeeded)
                    {
                        await userManager.AddToRoleAsync(user, item.Role);
                    }

                }
            }
        }

        //seed Technician สำหรับการทดสอบ
        public static async Task SeedTechnicians(IServiceProvider service)
        {
            var context = service.GetRequiredService<AppDbContext>();
            var userManager = service.GetRequiredService<UserManager<IdentityUser>>();
            var techUser = await userManager.FindByNameAsync("TECH001"); //ค้นหา user ที่มีชื่อ "TECH001" ในฐานข้อมูล ถ้าเจอจะได้ object ของ user นั้น
            if (techUser == null) return;//ถ้าไม่เจอ user "TECH001" ให้ return ออกจาก method

            //array ของ Technician สำหรับการทดสอบ
            var demoTechnicians = new[]
            {
                new Technician {
                    UserId = techUser.Id, Name = "สมชาย ใจดี",
                    Specialization = "เครื่องจักรกล" },
                new Technician {
                    Name = "กรวิทย์ จิตใจ",
                    Specialization = "เครื่องจักรกล" },
                new Technician {
                    Name = "พลวุฒิ มีหมายมาก",
                    Specialization = "ไฟฟ้า" },
            };

            foreach (var technician in demoTechnicians)
            {
                var exists = await context.Technicians.AnyAsync(t => t.Name == technician.Name); //ตรวจสอบว่ามี Technician ที่มี Name ตรงกับ Name ของ technician ใน demoTechnicians
                if (!exists) //ถ้าไม่มี Technician ที่มี Name ตรงกับ Name ของ technician ใน demoTechnicians ให้เพิ่ม Technician ใหม่
                {
                    context.Technicians.Add(technician);
                }
            }
            await context.SaveChangesAsync();//บันทึกการเปลี่ยนแปลงทั้งหมดใน context ลงในฐานข้อมูล

        }

        //seed Machine สำหรับการทดสอบ
        public static async Task SeedMachines(IServiceProvider service)
        {
            var context = service.GetRequiredService<AppDbContext>();
            //array ของ Machine สำหรับการทดสอบ
            var demoMachines = new[]
            {
                    new Machine { Code = "CP-001", Name = "เครื่องจักร A", Model = "Model A", Location = "โรงงาน 1", InstallDate = DateTime.Now.AddYears(-2), Status = MachineStatus.Running },
                    new Machine { Code = "EX-002", Name = "เครื่องจักร B", Model = "Model B", Location = "โรงงาน 2", InstallDate = DateTime.Now.AddYears(-1), Status = MachineStatus.Running },
                    new Machine { Code = "BM-001", Name = "เครื่องจักร C", Model = "Model C", Location = "โรงงาน 3", InstallDate = DateTime.Now.AddMonths(-6), Status = MachineStatus.Down}
            };
            //loop เช็คว่า Machine แต่ละตัวใน demoMachines มีอยู่ในฐานข้อมูลหรือไม่ ถ้าไม่มีให้เพิ่ม Machine ใหม่
            foreach (var machine in demoMachines)
            {
                var exists = await context.Machines.AnyAsync(m => m.Code == machine.Code); //ตรวจสอบว่ามี Machine ที่มี Code ตรงกับ Code ของ machine ใน demoMachines
                if (!exists) //ถ้าไม่มี Machine ที่มี Code ตรงกับ Code ของ machine ใน demoMachines ให้เพิ่ม Machine ใหม่
                {
                    context.Machines.Add(machine);
                }
                await context.SaveChangesAsync();
            }
        }

        //seed MaintenanceSchedules สำหรับการทดสอบ
        public static async Task SeedMaintenanceSchedules(IServiceProvider service)
        {
            var context = service.GetRequiredService<AppDbContext>();
            //array ของ MaintenanceSchedule สำหรับการทดสอบ
            var demoSchedules = new[]
            {
                (Code: "CP-001", IntervalDays: 7, DaysUntilDue: 3),
                (Code: "EX-002", IntervalDays: 15, DaysUntilDue: 12),
            };
            foreach (var item in demoSchedules)
            {
                var machine = await context.Machines.FirstOrDefaultAsync(m => m.Code == item.Code); //ค้นหา Machine ที่มี Code ตรงกับ Code ของ item ใน demoSchedules
                if (machine == null) continue; //ถ้าไม่เจอ Machine ให้ข้ามไปยัง item ถัดไป และใส่ continue เพื่อข้ามไปยัง iteration ถัดไปของ loop เพื่อไม่ให้เกิดข้อผิดพลาดในการเข้าถึง machine.Id

                var exists = await context.MaintenanceSchedules.AnyAsync(s => s.MachineId == machine.Id); //ตรวจสอบว่ามี MaintenanceSchedule ที่มี MachineId ตรงกับ Id ของ machine หรือไม่
                if (!exists) //ถ้าไม่มี MaintenanceSchedule ที่มี MachineId ตรงกับ Id ของ machine ให้เพิ่ม MaintenanceSchedule ใหม่
                {
                    context.MaintenanceSchedules.Add(new MaintenanceSchedule
                    {
                        MachineId = machine.Id,
                        IntervalDays = item.IntervalDays,
                        NextDueDate = DateTime.Now.AddDays(item.DaysUntilDue)
                    });
                }
            }
            await context.SaveChangesAsync();//บันทึกการเปลี่ยนแปลงทั้งหมดใน context ลงในฐานข้อมูล
        }
    }

}
