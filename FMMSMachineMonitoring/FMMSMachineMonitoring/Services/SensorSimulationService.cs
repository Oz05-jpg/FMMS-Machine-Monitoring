using FMMSMachineMonitoring.Data;
using FMMSMachineMonitoring.Models;
using FMMSMachineMonitoring.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace FMMSMachineMonitoring.Services
{
    public class SensorSimulationService : BackgroundService
    {
        private readonly IServiceScopeFactory _serviceScopeFactory;
        private readonly ILogger<SensorSimulationService> _logger;
        private readonly IConfiguration _configuration;

        public SensorSimulationService(IServiceScopeFactory serviceScopeFactory, ILogger<SensorSimulationService> logger, IConfiguration configuration)
        {
            _serviceScopeFactory = serviceScopeFactory;
            _logger = logger;
            _configuration = configuration;
        }

        private readonly Dictionary<string, SensorChannel[]> MachineChannels = new()
        {
            { "CP-001", new[] { SensorChannel.Temperature, SensorChannel.Pressure, SensorChannel.Vibration } },
            { "EX-002", new[] { SensorChannel.HeaterZoneTemp, SensorChannel.MotorCurrent, SensorChannel.ScrewSpeed } },
            { "BM-001", new[] { SensorChannel.BearingVibration, SensorChannel.MotorTemp, SensorChannel.PowerConsumption } }
        };
        private double GenerateRandomValue(SensorChannel channel)
        {
            double normal = channel switch
            {
                SensorChannel.Temperature => 175,
                SensorChannel.Pressure => 200,
                SensorChannel.Vibration => 2.5,
                SensorChannel.HeaterZoneTemp => 165,
                SensorChannel.MotorCurrent => 42,
                SensorChannel.ScrewSpeed => 1450,
                SensorChannel.BearingVibration => 3.1,
                SensorChannel.MotorTemp => 72,
                SensorChannel.PowerConsumption => 18.4,
                _ => throw new ArgumentOutOfRangeException(nameof(channel), $"Unexpected channel value: {channel}"),
            };
            var variance = _random.NextDouble() * 0.3 - 0.15; // -0.15 ถึง +0.15
            var result = normal * (1 + variance);
            return result;
        }

        private (double Warning, double Critical, bool IsHighDirection) GetThresholds(SensorChannel channel)
        {
            return channel switch
            {
                SensorChannel.Temperature => (195, 200, true),
                SensorChannel.Pressure => (180, 160, false),
                SensorChannel.Vibration => (3.75, 5.0, true),
                SensorChannel.HeaterZoneTemp => (180, 200, true),
                SensorChannel.MotorCurrent => (46, 50, true),
                SensorChannel.ScrewSpeed => (1300, 1150, false),
                SensorChannel.BearingVibration => (3.4, 3.7, true),
                SensorChannel.MotorTemp => (80, 85, true),
                SensorChannel.PowerConsumption => (20, 22, true),
                _ => throw new ArgumentOutOfRangeException(nameof(channel), $"Unexpected channel value: {channel}"),
            };
        }
        private readonly Random _random = new Random();

        private readonly Dictionary<(int, SensorChannel), int> _values = new(); // เกินเกณฑ์เหลืองติดกันกี่รอบ (ครบ 3 -> สร้าง alert)
        private readonly Dictionary<(int, SensorChannel), int> _normalCounts = new(); // ค่าปกติติดกันกี่รอบ (ครบ 5 -> ปิด alert)
        private readonly Dictionary<(int, SensorChannel), int> _warningAlertDurations = new(); // alert เหลืองที่เปิดอยู่ เหลืองติดกันกี่รอบ (ครบ 3 -> สร้างใบงาน)

        // ทุก 5 วินาที: สุ่มค่าเซนเซอร์ของทุกช่องในทุกเครื่อง แล้วตัดสินใจตามลำดับ
        //   ชั้น 1 ค่านี้เกินเกณฑ์เหลืองไหม · ชั้น 2 มี alert เปิดอยู่แล้วไหม · ชั้น 3 ต้องมีใบงานไหม
        // alert = การเตือน (เหลือง/แดง) · ใบงาน = งานซ่อมที่ช่างต้องทำ ทั้งสองอย่างแยกกัน
        // ตัวนับ 3 ตัวด้านบนเก็บแยกตามเครื่อง+ช่อง และหายไปถ้าปิดโปรแกรม
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (_configuration.GetValue<bool>("SensorSimulation:Enabled"))
            {
                _logger.LogInformation("Sensor Simulation Service is starting.");
            }
            else
            {
                _logger.LogInformation("Sensor Simulation Service is disabled in configuration.");
                return;
            }
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    using var scope = _serviceScopeFactory.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    var machines = await db.Machines.ToListAsync();
                    // วนดูเครื่องจักรทีละเครื่อง แล้วสุ่มค่าเซนเซอร์ให้ทุกช่อง (channel) ของเครื่องนั้น
                    foreach (var machine in machines)
                    {

                        if (MachineChannels.TryGetValue(machine.Code, out var channels))
                        {
                            foreach (var channel in channels)
                            {
                                // สร้างค่าที่อ่านได้ 1 ค่า (ข้อมูลจำลอง) เตรียมบันทึกลงตาราง SensorReadings
                                var reading = new SensorReading
                                {
                                    MachineId = machine.Id,
                                    Channel = channel,
                                    Value = GenerateRandomValue(channel),
                                    DateTime = DateTime.UtcNow
                                };
                                db.SensorReadings.Add(reading);


                                var activeAlert = await db.Alerts.FirstOrDefaultAsync(a =>
                                    a.MachineId == machine.Id &&
                                    a.Channel == channel &&
                                    a.ClearedAt == null);

                                // ดึงเกณฑ์ของช่องนี้: เหลือง (warning), แดง (critical) และบอกว่าค่ายิ่งสูงยิ่งแย่ หรือยิ่งต่ำยิ่งแย่
                                var (warning, critical, isHighDirection) = GetThresholds(channel);

                                // ค่ารอบนี้เกินเกณฑ์เหลืองไหม (true = ผิดปกติ)
                                bool isExceedingWarning = isHighDirection ? reading.Value > warning : reading.Value < warning;

                                // ชั้นที่ 1: ค่าเกินเกณฑ์ไหม
                                // เกิน -> จัดการ alert (ข้างล่างนี้) · ไม่เกิน -> ไปฝั่ง else นับค่าปกติ (ปกติติดกัน 5 รอบ ปิด alert)
                                if (isExceedingWarning)
                                {
                                    // นับว่าเกินเกณฑ์ติดกันกี่รอบแล้ว และล้างตัวนับค่าปกติ
                                    _values.TryGetValue((machine.Id, channel), out int currentValue);
                                    int newValue = currentValue + 1;
                                    _values[(machine.Id, channel)] = newValue;
                                    _normalCounts[(machine.Id, channel)] = 0;

                                    bool isCritical = isHighDirection ? reading.Value > critical : reading.Value < critical;
                                    var severity = isCritical ? AlertSeverity.Critical : AlertSeverity.Warning;
                                    var threshold = isCritical ? critical : warning;

                                    // ชั้นที่ 2: เครื่องนี้ ช่องนี้ มี alert ที่ยังไม่ปิดอยู่ไหม
                                    // มี -> อัปเดต alert เดิม · ไม่มี -> รอเกินติดกันครบ 3 รอบ แล้วสร้าง alert ใหม่
                                    if (activeAlert != null)
                                    {
                                        var previousSeverity = activeAlert.Severity; // เก็บระดับเดิมไว้ก่อนเขียนทับ จะได้รู้ว่าเปลี่ยนระดับไหม
                                        activeAlert.Value = reading.Value;
                                        activeAlert.Threshold = threshold;
                                        activeAlert.Severity = severity;

                                        if (severity != AlertSeverity.Warning)
                                        {
                                            _warningAlertDurations[(machine.Id, channel)] = 0; // ไม่ใช่เหลืองแล้ว -> ล้างตัวนับรอบเหลือง
                                            // ชั้นที่ 3: alert เพิ่งเปลี่ยนจากเหลืองเป็นแดงในรอบนี้ไหม
                                            // ใช่ -> หาใบเปิดของเครื่อง+ช่องนี้ · มี -> เปลี่ยนใบเดิมเป็นด่วน · ไม่มี -> สร้างใบด่วนใหม่
                                            if (severity == AlertSeverity.Critical && previousSeverity != AlertSeverity.Critical)
                                            {
                                                var openWorkOrder = await db.WorkOrders.FirstOrDefaultAsync(wo => wo.Alert != null &&
                                                  wo.Alert.MachineId == machine.Id &&
                                                  wo.Alert.Channel == channel &&
                                                  wo.ClosedDate == null);

                                                // หาใบที่ยังไม่ปิดของเครื่องนี้ ช่องนี้ (ไม่เจอ = null) · ไม่ดูว่ามาจาก alert ตัวไหน เพื่อไม่ให้เกิดใบซ้ำ
                                                if (openWorkOrder == null)
                                                {
                                                    // ไม่มีใบเปิดอยู่ -> สร้างใบด่วนใบใหม่
                                                    var workOrderForCritical = new WorkOrder
                                                    {
                                                        MachineId = machine.Id,
                                                        Alert = activeAlert,
                                                        Description = $"Sensor {channel} exceeded critical threshold. Measured: {reading.Value:F2}, Threshold: {critical:F2}",
                                                        Urgency = UrgencyStatus.Urgent,
                                                        CreatedDate = DateTime.UtcNow
                                                    };
                                                    db.WorkOrders.Add(workOrderForCritical);
                                                }
                                                else
                                                {
                                                    // มีใบเปิดอยู่แล้ว -> เปลี่ยนใบเดิมเป็นด่วน (ไม่สร้างใบซ้ำ)
                                                    openWorkOrder.Urgency = UrgencyStatus.Urgent;

                                                }
                                            }

                                        }

                                        else
                                        {
                                            // ยังเป็นเหลืองอยู่ -> บวกตัวนับ "เหลืองมากี่รอบแล้ว" เพิ่ม 1
                                            _warningAlertDurations.TryGetValue((machine.Id, channel), out int warningDuration);
                                            _warningAlertDurations[(machine.Id, channel)] = warningDuration + 1;



                                        }
                                    }
                                    // ยังไม่มี alert และเกินติดกันครบ 3 รอบ -> สร้าง alert ใหม่
                                    else if (newValue >= 3)
                                    {
                                        var alert = new Alert
                                        {
                                            MachineId = machine.Id,
                                            Channel = channel,
                                            Value = reading.Value,
                                            Threshold = threshold,
                                            Severity = severity,
                                            DetectedAt = DateTime.UtcNow
                                        };
                                        db.Alerts.Add(alert);

                                        // เริ่มตัวนับรอบเหลือง: alert ใหม่เป็นเหลืองนับ 1, เป็นแดงนับ 0
                                        if (severity == AlertSeverity.Warning)
                                        {
                                            _warningAlertDurations[(machine.Id, channel)] = 1;
                                        }
                                        else
                                        {
                                            _warningAlertDurations[(machine.Id, channel)] = 0;
                                        }

                                        // alert ใหม่เป็นแดงเลย: หาใบเปิดของเครื่อง+ช่องนี้ก่อน
                                        // มีใบเปิดอยู่ -> เปลี่ยนใบเดิมเป็นด่วน · ไม่มี -> สร้างใบด่วนใหม่ผูกกับ alert ใหม่
                                        if (severity == AlertSeverity.Critical)
                                        {
                                            var openWorkOrder = await db.WorkOrders.FirstOrDefaultAsync(wo => wo.Alert != null &&
                                              wo.Alert.MachineId == machine.Id &&
                                              wo.Alert.Channel == channel &&
                                              wo.ClosedDate == null);
                                            // หาใบที่ยังไม่ปิดของเครื่องนี้ ช่องนี้ (ไม่เจอ = null) · ไม่ดูว่ามาจาก alert ตัวไหน เพื่อไม่ให้เกิดใบซ้ำ
                                            if (openWorkOrder == null)
                                            {
                                                var workOrderForCritical = new WorkOrder
                                                {
                                                    MachineId = machine.Id,
                                                    Alert = alert,
                                                    Description = $"Sensor {channel} exceeded critical threshold. Measured: {reading.Value:F2}, Threshold: {critical:F2}",
                                                    Urgency = UrgencyStatus.Urgent,
                                                    CreatedDate = DateTime.UtcNow
                                                };
                                                db.WorkOrders.Add(workOrderForCritical);
                                            }
                                            // มีใบเปิดอยู่แล้ว -> เปลี่ยนใบเดิมเป็นด่วน (ไม่สร้างใบซ้ำ)
                                            else
                                            {
                                                openWorkOrder.Urgency = UrgencyStatus.Urgent;
                                            }
                                        }
                                    }
                                }
                                else
                                {
                                    _values[(machine.Id, channel)] = 0; // ค่าปกติ -> ล้างตัวนับรอบที่เกินเกณฑ์
                                    _normalCounts.TryGetValue((machine.Id, channel), out int normalCount);
                                    int newNormalCount = normalCount + 1;
                                    _normalCounts[(machine.Id, channel)] = newNormalCount;

                                    // ค่าปกติติดกันครบ 5 รอบ และมี alert เปิดอยู่ -> ปิด alert
                                    if (newNormalCount >= 5 && activeAlert != null)
                                    {
                                        activeAlert.ClearedAt = DateTime.UtcNow;
                                        _normalCounts[(machine.Id, channel)] = 0; // ปิด alert แล้ว เริ่มนับค่าปกติใหม่
                                        _warningAlertDurations[(machine.Id, channel)] = 0; // และล้างตัวนับรอบเหลือง
                                    }
                                }
                                // alert เหลืองที่เปิดอยู่: เหลืองติดกันครบ 3 รอบ -> สร้างใบงาน
                                // (alert ที่เพิ่งสร้างในรอบนี้ยังไม่เข้าเงื่อนไขนี้ รอรอบถัดไป)
                                if (activeAlert != null && activeAlert.Severity == AlertSeverity.Warning && activeAlert.ClearedAt == null)
                                {
                                    // รอบปกติทำให้ "เหลืองติดกัน" ขาด -> เริ่มนับใหม่จาก 0 (รอบที่เกินเกณฑ์ถูกนับไปแล้วด้านบน)
                                    if (!isExceedingWarning)
                                    {
                                        _warningAlertDurations[(machine.Id, channel)] = 0;
                                    }

                                    // ครบ 3 รอบ และยังไม่มีใบเปิดของเครื่องนี้ช่องนี้ -> สร้างใบงาน (ความด่วนขึ้นกับเครื่อง)
                                    if (_warningAlertDurations[(machine.Id, channel)] >= 3)
                                    {
                                        bool hasWarningWorkOrder = await db.WorkOrders.AnyAsync(wo => wo.Alert != null &&
                                        wo.Alert.MachineId == machine.Id &&
                                        wo.Alert.Channel == channel &&
                                        wo.ClosedDate == null);
                                        if (!hasWarningWorkOrder)
                                        {
                                            var urgency = machine.Code switch
                                            {
                                                "CP-001" => UrgencyStatus.High,
                                                "EX-002" => UrgencyStatus.Medium,
                                                "BM-001" => UrgencyStatus.Medium,
                                                _ => UrgencyStatus.Medium
                                            };

                                            var workOrderForWarning = new WorkOrder
                                            {
                                                MachineId = machine.Id,
                                                Alert = activeAlert,
                                                Description = $"Sensor {channel} has been in WARNING state for 3 consecutive readings. Current value: {reading.Value:F2}, Threshold: {warning:F2}",
                                                Urgency = urgency,
                                                CreatedDate = DateTime.UtcNow
                                            };
                                            db.WorkOrders.Add(workOrderForWarning);
                                        }
                                    }
                                }
                            }
                        }
                        else
                        {
                            _logger.LogWarning($"No channels defined for machine code: {machine.Code}");
                        }
                    }
                    await db.SaveChangesAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "An error occurred while simulating sensor readings.");
                }
            }
        }
    }
}
