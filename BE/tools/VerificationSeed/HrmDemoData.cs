namespace OnePortal.VerificationSeed;

using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OnePortal.Application.Services.Hrm;
using OnePortal.Contract.Services.V1.Hrm.Insurance;
using OnePortal.Contract.Services.V1.Hrm.Payroll;
using OnePortal.Domain.Entities.Hrm;
using OnePortal.Persistence;

internal static class HrmDemoData
{
    internal static async Task AddAsync(ApplicationDbContext context, Guid[] people, Guid adminId, CancellationToken cancellationToken)
    {
        var rules = await context.HrmStatutoryRules.AsNoTracking().OrderByDescending(row => row.EffectiveFrom).ToListAsync(cancellationToken);
        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now.AddHours(7));
        var firstMonth = new DateOnly(today.Year, today.Month, 1).AddMonths(-12);
        for (var index = 0; index < DemoDataSeed.MinimumRows; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var number = index + 1;
            var branch = new HrmBranch { Code = $"CN-D{number:00}", Name = $"Văn phòng mẫu {number:00}", InsuranceRegion = index % 4 + 1 };
            var department = new HrmDepartment { BranchId = branch.Id, Code = $"PB-D{number:00}", Name = $"Nhóm vận hành {number:00}" };
            var position = new HrmPosition { DepartmentId = department.Id, Code = $"CV-D{number:00}", Name = $"Chuyên viên nghiệp vụ {number:00}" };
            var employee = new HrmEmployee { BranchId = branch.Id, DepartmentId = department.Id, PositionId = position.Id, UserId = people[index],
                EmployeeCode = $"NV-D{number:00}", FullName = $"Thành viên mẫu {number:00}", WorkEmail = $"demo-{number:00}@oneportal.test",
                PhoneNumber = $"090010{number:0000}", HireDate = firstMonth.AddMonths(-1) };
            var shift = new HrmShiftDefinition { Code = $"CA-D{number:00}", Name = $"Ca hành chính {number:00}", StartTime = new(8, 0), EndTime = new(17, 0), BreakMinutes = 60 };
            var contract = new HrmLaborContract { EmployeeId = employee.Id, ContractNumber = $"HD-D{number:00}", ContractType = "Indefinite",
                EffectiveFrom = employee.HireDate, SignedDate = employee.HireDate, BaseSalary = 18_000_000 + index * 250_000, InsuranceSalary = 10_000_000 };
            var vehicle = new HrmVehicle { Code = $"XE-D{number:00}", Name = $"Xe công tác {number:00}", Seats = index % 2 == 0 ? 7 : 16 };
            var welfare = new HrmBenefitPolicy { Code = $"PL-D{number:00}", Name = $"Hỗ trợ phúc lợi {number:00}", Amount = 500_000 + index * 25_000, PayoutMode = "Payroll" };
            var job = new HrmJobPosting { BranchId = branch.Id, DepartmentId = department.Id, Slug = $"chuyen-vien-demo-{number:00}",
                Title = $"Chuyên viên vận hành {number:00}", Description = "Phối hợp chăm sóc khách hàng và vận hành nội bộ.", Deadline = today.AddDays(20 + index), Status = "Open" };
            var cycle = new HrmReviewCycle { Name = $"Đánh giá năng lực {number:00}", StartDate = today.AddDays(-10), EndDate = today.AddDays(10), DueDate = today.AddDays(15 + index) };
            context.AddRange(branch, department, position, employee, shift, contract, vehicle, welfare, job, cycle,
                new HrmEmployeeDependent { EmployeeId = employee.Id, FullName = $"Người phụ thuộc mẫu {number:00}", Relationship = "Child", EffectiveFrom = employee.HireDate, IsApprovedForTax = true },
                new HrmContractAddendum { ContractId = contract.Id, AddendumNumber = $"PLHD-D{number:00}", EffectiveFrom = firstMonth,
                    BaseSalary = contract.BaseSalary, InsuranceSalary = contract.InsuranceSalary, Summary = "Xác nhận mức lương kỳ mẫu." },
                new HrmHoliday { HolidayDate = today.AddDays(25 + index), Name = $"Ngày nghỉ nội bộ mẫu {number:00}" },
                new HrmShiftAssignment { EmployeeId = employee.Id, ShiftId = shift.Id, WorkDate = today.AddDays(index % 6) },
                new HrmPunch { EmployeeId = employee.Id, BranchId = branch.Id, RequestId = Guid.NewGuid(), WorkDate = today.AddDays(-1),
                    PunchedAtUtc = DateTime.SpecifyKind(today.AddDays(-1).ToDateTime(new(1, 0)), DateTimeKind.Utc), Direction = "In", Source = "Demo", RecordedByUserId = people[index] },
                new HrmLeaveBalance { EmployeeId = employee.Id, Year = today.Year, EntitledDays = 12, UsedDays = index % 5 },
                new HrmRequest { EmployeeId = employee.Id, Kind = "Trip", Subject = "Gặp đối tác", StartDate = today.AddDays(1 + index), EndDate = today.AddDays(1 + index),
                    VehicleId = vehicle.Id, Quantity = 1, CreatedAtUtc = now.AddDays(-index) },
                new HrmCandidate { JobId = job.Id, FullName = $"Ứng viên mẫu {number:00}", Email = $"candidate-{number:00}@example.test", Phone = $"090020{number:0000}", CreatedAtUtc = now.AddDays(-index) },
                new HrmPerformanceReview { CycleId = cycle.Id, EmployeeId = employee.Id, SelfScore = 80 + index % 6, Feedback = "Hoàn thành các mục tiêu trong kỳ." },
                new HrmInsuranceProfile { EmployeeId = employee.Id, SocialInsuranceCode = $"DEMO-BH-{number:000}", MedicalFacility = "Cơ sở khám minh họa" },
                new HrmInsuranceDeclaration { EmployeeId = employee.Id, EffectiveDate = today, Action = "AdjustSalary", OldSalary = 9_500_000,
                    NewSalary = contract.InsuranceSalary, Reason = "Điều chỉnh mức đóng theo phụ lục mẫu", UpdatedByUserId = adminId },
                new HrmAnnouncement { Title = $"Bản tin nhân sự {number:00}", Summary = "Lịch làm việc, nhắc bàn giao và thời hạn gửi đề xuất.", PublishedAtUtc = now.AddDays(-index), IsDemo = true },
                new HrmScheduleEvent { Title = $"Họp nhóm {number:00}", Description = "Cập nhật tiến độ và phân công công việc.",
                    EventDate = today.AddDays(index), StartTime = new(9, 0), EndTime = new(10, 0), IsDemo = true });
            AddPayroll(context, employee, contract, branch.InsuranceRegion, rules, firstMonth.AddMonths(index), today, adminId);
        }
    }

    private static void AddPayroll(ApplicationDbContext context, HrmEmployee employee, HrmLaborContract contract, int region,
        IReadOnlyList<HrmStatutoryRule> rules, DateOnly firstDay, DateOnly today, Guid adminId)
    {
        var payDate = firstDay.AddMonths(1).AddDays(4);
        var rule = rules.FirstOrDefault(row => row.EffectiveFrom <= payDate) ?? rules[^1];
        var values = HrmPayrollCalculator.Calculate(rule, JsonSerializer.Deserialize<TaxBracket[]>(rule.PitBrackets)!,
            new(payDate, contract.BaseSalary, contract.InsuranceSalary, 22, 22, region, 1, "Progressive", 0, 0, 1));
        var attendance = new HrmAttendancePeriod { StartDate = firstDay, EndDate = firstDay.AddMonths(1).AddDays(-1), StandardDays = 22, Status = "Locked" };
        var payroll = new HrmPayrollPeriod { AttendancePeriodId = attendance.Id, StatutoryRuleId = rule.Id, PayDate = payDate,
            Status = payDate <= today ? "Approved" : "Calculated", ApprovedByUserId = payDate <= today ? adminId : null };
        context.AddRange(attendance, payroll,
            new HrmTimesheet { PeriodId = attendance.Id, EmployeeId = employee.Id, PaidDays = attendance.StandardDays },
            new HrmPayslip { PeriodId = payroll.Id, EmployeeId = employee.Id, EmployeeCode = employee.EmployeeCode, EmployeeName = employee.FullName,
                StandardDays = 22, PaidDays = 22, BaseSalary = contract.BaseSalary, Gross = values.Gross, InsuranceBase = values.InsuranceBase,
                EmployeeInsurance = values.EmployeeSocial + values.EmployeeHealth + values.EmployeeUnemployment,
                EmployeeSocial = values.EmployeeSocial, EmployeeHealth = values.EmployeeHealth, EmployeeUnemployment = values.EmployeeUnemployment,
                EmployerInsurance = values.EmployerInsurance, UnionFee = values.UnionFee, Tax = values.Tax, Net = values.Net, EmployerCost = values.EmployerCost });
    }
}
