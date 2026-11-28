namespace OnePortal.Persistence.Initialization;

using Microsoft.EntityFrameworkCore;
using OnePortal.Domain.Entities.Hrm;
using OnePortal.Domain.Entities.Tenancy;

public sealed class HrmDemoSeed : ITenantSeedStep
{
    public string AppKey => TenantDefaults.HrmKey;
    public string TenantKey => "hrm-demo";
    public string Key => "demo";
    public int Version => 2;

    public async Task ApplyAsync(ApplicationDbContext context, string tenantName, CancellationToken cancellationToken)
    {
        if (await context.HrmEmployees.AsNoTracking().AnyAsync(cancellationToken)) return;

        // Foundation and demo can run in the same transaction before the initializer saves.
        var branch = context.HrmBranches.Local.SingleOrDefault(row => row.Code == "HCM")
            ?? await context.HrmBranches.SingleAsync(row => row.Code == "HCM", cancellationToken);
        var departments = context.HrmDepartments.Local.OrderBy(row => row.Code).ToArray();
        if (departments.Length == 0) departments = await context.HrmDepartments.OrderBy(row => row.Code).ToArrayAsync(cancellationToken);
        var position = context.HrmPositions.Local.SingleOrDefault(row => row.Code == "CV")
            ?? await context.HrmPositions.SingleAsync(row => row.Code == "CV", cancellationToken);
        var shifts = context.HrmShiftDefinitions.Local.OrderBy(row => row.Code).ToArray();
        if (shifts.Length == 0) shifts = await context.HrmShiftDefinitions.OrderBy(row => row.Code).ToArrayAsync(cancellationToken);

        var utcNow = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(utcNow.AddHours(7));
        var shift = shifts.Single(row => row.Code == "HC");
        var names = new[] { "Nguyễn Minh Anh", "Trần Bảo Ngọc", "Lê Hoàng Phúc", "Phạm Gia Hân", "Đặng Quốc Bảo",
            "Võ Thùy Dương", "Bùi Khánh Linh", "Đỗ Thanh Tùng", "Ngô Hải Yến", "Phan Đức Huy", "Vũ Thảo My", "Hoàng Trung Hiếu" };
        var people = names.Select((name, i) => new HrmEmployee { FullName = name, EmployeeCode = $"NV-{i+1:0000}",
            WorkEmail = $"nhanvien{i+1:00}@example.test", HireDate = today.AddDays(-330 + i), IsDemo = true, BranchId = branch.Id,
            DepartmentId = departments[i % departments.Length].Id, PositionId = position.Id, Status = i == 10 ? "Onboarding" : i == 11 ? "Probation" : "Active" }).ToArray();
        context.HrmEmployees.AddRange(people);
        var first = new DateOnly(today.Year, 1, 1);
        var until = first.AddYears(1);
        foreach (var employee in people)
        {
            var index = Array.IndexOf(people, employee);
            context.HrmLaborContracts.Add(new HrmLaborContract { EmployeeId = employee.Id, ContractNumber = $"DEMO-{index+1:000}",
                ContractType = index < 2 ? "FixedTerm" : "Indefinite", SignedDate = employee.HireDate, EffectiveFrom = employee.HireDate,
                EffectiveTo = index < 2 ? today.AddDays(12 + index) : null, BaseSalary = 22_000_000 + index * 750_000,
                InsuranceSalary = 14_000_000 + index * 500_000 });
            for (var day = first; day < until; day = day.AddDays(1))
            {
                if ((day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) && day != today) continue;
                var definition = day >= today.AddDays(-14) && day <= today ? shift : shifts[(index + day.Day / 7) % shifts.Length];
                context.HrmShiftAssignments.Add(new HrmShiftAssignment { EmployeeId = employee.Id, ShiftId = definition.Id, WorkDate = day });
            }
            for (var daysAgo = 0; daysAgo < 31; daysAgo++)
            {
                if ((daysAgo + index) % 7 == 5 || daysAgo >= 14) continue;
                var day = today.AddDays(-daysAgo);
                if ((day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) && day != today) continue;
                var start = DateTime.SpecifyKind(day.ToDateTime(new TimeOnly(8, 0)).AddHours(-7).AddMinutes((index + daysAgo) % 5 == 0 ? 12 : -5 + index % 6), DateTimeKind.Utc);
                var end = DateTime.SpecifyKind(day.ToDateTime(new TimeOnly(17, 30)).AddHours(-7).AddMinutes(index % 9), DateTimeKind.Utc);
                if (start <= utcNow) context.HrmPunches.Add(DemoPunch(employee, day, start, "In"));
                if (daysAgo != 0 || end < utcNow) context.HrmPunches.Add(DemoPunch(employee, day, end, "Out"));
            }
        }
        context.HrmRequests.AddRange(
            new HrmRequest { EmployeeId = people[3].Id, Kind = "Trip", Subject = "Gặp đối tác tại Đà Nẵng", StartDate = today, EndDate = today, Quantity = 1, Status = "Approved", CreatedAtUtc = utcNow },
            new HrmRequest { EmployeeId = people[6].Id, Kind = "Leave", Subject = "Nghỉ phép năm", StartDate = today, EndDate = today, Quantity = 1, Status = "Approved", CreatedAtUtc = utcNow },
            new HrmRequest { EmployeeId = people[5].Id, Kind = "Overtime", Subject = "Hỗ trợ đợt phát hành", StartDate = today.AddDays(1), EndDate = today.AddDays(1),
                StartTime = new TimeOnly(18, 0), EndTime = new TimeOnly(20, 0), Quantity = 2, CreatedAtUtc = utcNow });

        context.HrmAnnouncements.AddRange(
            Announcement("Lịch nghỉ và bàn giao cuối tháng", "Hoàn tất bàn giao công việc trước ngày nghỉ theo lịch từng phòng ban.", "Policy", utcNow),
            Announcement("Chúc mừng sinh nhật tháng này", "Gửi lời chúc đến các đồng nghiệp có sinh nhật trong tháng.", "Welfare", utcNow.AddDays(-1)),
            Announcement("Cập nhật quy trình giải trình công", "Gửi đơn và kiểm tra tiến độ xử lý trong cổng nhân viên.", "General", utcNow.AddDays(-2)));
        context.HrmScheduleEvents.AddRange(
            Event("Rà soát hợp đồng đến hạn", "Nhân sự & Hành chính", "Critical", today, 9),
            Event("Duyệt kế hoạch tăng ca", "Kỹ thuật & Sản phẩm", "Urgent", today, 11),
            Event("Phỏng vấn chuyên viên backend", "Tuyển dụng", "Routine", today.AddDays(1), 14));
    }

    private static HrmPunch DemoPunch(HrmEmployee employee, DateOnly day, DateTime when, string direction) => new()
    { EmployeeId = employee.Id, BranchId = employee.BranchId, RequestId = Guid.NewGuid(), WorkDate = day, PunchedAtUtc = when, Direction = direction, Source = "Demo" };

    private static HrmAnnouncement Announcement(string title, string summary, string category, DateTime when) =>
        new() { Title = title, Summary = summary, Category = category, PublishedAtUtc = when, IsDemo = true };

    private static HrmScheduleEvent Event(string title, string description, string priority, DateOnly day, int hour) =>
        new() { Title = title, Description = description, Priority = priority, EventDate = day, StartTime = new TimeOnly(hour, 0), EndTime = new TimeOnly(hour + 1, 0), IsDemo = true };
}
