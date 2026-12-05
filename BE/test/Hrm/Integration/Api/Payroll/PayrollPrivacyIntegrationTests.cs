namespace OnePortal.Tests.Hrm.Integration.Api.Payroll;

using OnePortal.Testing.Fixtures;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OnePortal.Domain.Entities.Tenancy;
using Xunit;
using static OnePortal.Tests.Hrm.Integration.Fixtures.HrmApiTestData;

[Collection(PostgresApiCollection.Name)]
public sealed class PayrollPrivacyIntegrationTests(PostgresApiFixture fixture)
{
    [Fact]
    public async Task OvernightCorrectionAndOvertimeFollowTheStartOfTheShiftAcrossMonths()
    {
        var owner = await fixture.AddUserAsync(isPlatformAdmin: true);
        var worker = await fixture.AddUserAsync();
        using var admin = fixture.CreateClientFor(owner.Id, "User");
        using var staff = fixture.CreateClientFor(worker.Id, "User");
        var key = NewKey();
        var tenantId = await CreateTenantAsync(admin, key, owner.Email);
        await AddMemberAsync(fixture, tenantId, worker.Id);
        var root = Root(key);
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        var nextMonth = new DateOnly(today.Year, today.Month, 1).AddMonths(-1);
        var month = nextMonth.AddMonths(-1);
        var shiftDay = nextMonth.AddDays(-1);
        var org = await GetAsync(admin, root + "/admin/org");
        const string employeeCode = "HRM-NIGHT";
        var employee = await SaveEmployeeAsync(admin, root, org.GetProperty("branches")[0].GetProperty("id").GetGuid(),
            org.GetProperty("departments")[0].GetProperty("id").GetGuid(), org.GetProperty("positions")[0].GetProperty("id").GetGuid(),
            worker.Id, worker.Email, employeeCode, month);
        var nightShift = (await GetAsync(admin, root + "/admin/shifts/definitions")).EnumerateArray()
            .Single(row => row.GetProperty("code").GetString() == "CA3").GetProperty("id").GetGuid();
        await ValueAsync(await admin.PostAsJsonAsync(root + "/admin/timeline/assign-batch",
            new { shiftId = nightShift, employeeIds = new[] { employee }, start = shiftDay, end = nextMonth }));

        await ValueAsync(await admin.PostAsJsonAsync(root + "/admin/attendance/import-punches", new { rows = new[]
        {
            new { employeeCode, punchedAt = $"{shiftDay:yyyy-MM-dd}T21:00:00+07:00", direction = "In" },
            new { employeeCode, punchedAt = $"{nextMonth:yyyy-MM-dd}T07:00:00+07:00", direction = "Out" }
        }}));
        async Task<Guid> SubmitAsync(string kind, DateOnly startDate, DateOnly endDate, string startTime, string endTime) =>
            (await ValueAsync(await staff.PostAsJsonAsync(root + "/me/requests", new
            { kind, subject = kind, startDate, endDate, startTime, endTime, quantity = 0 }))).GetGuid();
        Task<HttpResponseMessage> ApproveAsync(Guid requestId) => admin.PutAsJsonAsync(root + $"/admin/requests/{requestId}/review",
            new { decision = "Approved", expectedRevision = 1 });

        var correction = await SubmitAsync("Correction", shiftDay, nextMonth, "22:15", "05:45");
        await ValueAsync(await ApproveAsync(correction));
        var replacement = await SubmitAsync("Correction", shiftDay, nextMonth, "22:00", "06:00");
        await ValueAsync(await ApproveAsync(replacement));
        var records = await fixture.WithTenantDatabaseAsync(tenantId, "hrm", db => db.HrmPunches.AsNoTracking()
            .Where(row => row.EmployeeId == employee && row.WorkDate == shiftDay).ToListAsync());
        Assert.Equal(2, records.Count(row => row.Source == "CardImport"));
        Assert.Equal(2, records.Count(row => row.Source == "CorrectionOverride"));
        var daily = (await GetAsync(admin, root + $"/admin/attendance/daily?date={shiftDay:yyyy-MM-dd}")).EnumerateArray()
            .Single(row => row.GetProperty("employeeId").GetGuid() == employee);
        Assert.Equal(shiftDay.ToDateTime(new TimeOnly(15, 0), DateTimeKind.Utc), daily.GetProperty("firstInUtc").GetDateTime());
        Assert.Equal(shiftDay.ToDateTime(new TimeOnly(23, 0), DateTimeKind.Utc), daily.GetProperty("lastOutUtc").GetDateTime());

        var overtime = await SubmitAsync("Overtime", shiftDay, nextMonth, "23:00", "01:00");
        await ValueAsync(await ApproveAsync(overtime));
        var overlapping = await SubmitAsync("Overtime", nextMonth, nextMonth, "00:30", "02:00");
        using var overlap = await ApproveAsync(overlapping);
        Assert.Equal(HttpStatusCode.Conflict, overlap.StatusCode);
        await ValueAsync(await staff.PutAsJsonAsync(root + $"/me/requests/{overlapping}/cancel", new { expectedRevision = 1 }));

        foreach (var (start, expectedHours) in new[] { (month, 2m), (nextMonth, 0m) })
        {
            var period = (await ValueAsync(await admin.PostAsJsonAsync(root + "/admin/attendance/periods", new { startDate = start, standardDays = 1 }))).GetGuid();
            await ValueAsync(await admin.PutAsJsonAsync(root + $"/admin/attendance/periods/{period}/lock", new { expectedRevision = 1 }));
            var sheet = (await GetAsync(admin, root + $"/admin/attendance/periods/{period}/monthly")).EnumerateArray()
                .Single(row => row.GetProperty("employeeId").GetGuid() == employee);
            Assert.Equal(expectedHours, sheet.GetProperty("overtimeHours").GetDecimal());
            if (expectedHours > 0) Assert.Equal(1, sheet.GetProperty("paidDays").GetDecimal());
        }
        using var locked = await staff.PostAsJsonAsync(root + "/me/requests", new
        { kind = "Correction", subject = "Đã chốt", startDate = shiftDay, endDate = nextMonth, startTime = "22:00", endTime = "06:00", quantity = 0 });
        Assert.Equal(HttpStatusCode.Conflict, locked.StatusCode);
    }

    [Fact]
    public async Task HrmProvisioningAndScopeKeepEmployeesAndPayslipsPrivate()
    {
        var owner = await fixture.AddUserAsync(isPlatformAdmin: true);
        var worker = await fixture.AddUserAsync();
        var other = await fixture.AddUserAsync();
        using var admin = fixture.CreateClientFor(owner.Id, "User");
        using var employeeClient = fixture.CreateClientFor(worker.Id, "Admin");
        using var otherClient = fixture.CreateClientFor(other.Id, "Admin");
        using var guest = fixture.CreateAnonymousClient();
        var key = NewKey();
        var tenantId = await CreateTenantAsync(admin, key, owner.Email);
        var alternateKey = NewKey();
        await CreateTenantAsync(admin, alternateKey, owner.Email);
        var root = Root(key);

        var apps = await GetAsync(guest, $"/api/v1/portal/workspaces/{key}/applications");
        Assert.Contains("hrm", apps.GetProperty("appKeys").EnumerateArray().Select(row => row.GetString()));
        Assert.Equal(HttpStatusCode.NotFound, (await guest.GetAsync("/api/v1/hrm/careers/jobs")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await guest.GetAsync($"/t/{key}/api/v1/landing/hrm/careers/jobs")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync(root + "/admin/dashboard")).StatusCode);

        await AddMemberAsync(fixture, tenantId, worker.Id);
        await AddMemberAsync(fixture, tenantId, other.Id);
        Assert.Equal(HttpStatusCode.Forbidden, (await employeeClient.GetAsync(root + "/admin/dashboard")).StatusCode);
        var org = await GetAsync(admin, root + "/admin/org");
        Assert.Equal(2, org.GetProperty("branches").GetArrayLength());
        Assert.Equal(5, (await GetAsync(admin, root + "/admin/shifts/definitions")).GetArrayLength());
        Assert.True(await fixture.WithTenantDatabaseAsync(tenantId, "hrm", db => db.Database.SqlQueryRaw<bool>(
            "SELECT bool_and(rowsecurity) AS \"Value\" FROM pg_tables WHERE schemaname = 'hrm'").SingleAsync()));
        var branch = org.GetProperty("branches")[0];
        var branchId = branch.GetProperty("id").GetGuid();
        var departmentId = org.GetProperty("departments")[0].GetProperty("id").GetGuid();
        var positionId = org.GetProperty("positions")[0].GetProperty("id").GetGuid();
        await ValueAsync(await admin.PutAsJsonAsync(root + $"/admin/org/branches/{branchId}", new
        {
            code = branch.GetProperty("code").GetString(), name = branch.GetProperty("name").GetString(), insuranceRegion = 1,
            latitude = 10.77, longitude = 106.70, geofenceRadiusMeters = 150, isActive = true, expectedRevision = 1
        }));
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        var start = new DateOnly(today.Year, today.Month, 1).AddMonths(-1);
        var workDay = start.AddDays(5);
        var employee = await SaveEmployeeAsync(admin, root, branchId, departmentId, positionId, worker.Id, worker.Email, "HRM-01", start);
        var employeeTwo = await SaveEmployeeAsync(admin, root, branchId, departmentId, positionId, other.Id, other.Email, "HRM-02", start);
        Assert.Empty((await GetAsync(admin, Root(alternateKey) + "/admin/employees")).EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(Root(alternateKey) + $"/admin/employees/{employee}")).StatusCode);

        var requestId = Guid.NewGuid();
        var invalidPunch = await employeeClient.PostAsJsonAsync(root + "/me/punches", new { requestId, direction = "In", latitude = 11.0, longitude = 106.70, accuracyMeters = 10 });
        Assert.Equal(HttpStatusCode.BadRequest, invalidPunch.StatusCode);
        var input = new { requestId, direction = "In", latitude = 10.77, longitude = 106.70, accuracyMeters = 10 };
        var punch = await ValueAsync(await employeeClient.PostAsJsonAsync(root + "/me/punches", input));
        Assert.Equal(punch.GetProperty("id").GetGuid(), (await ValueAsync(await employeeClient.PostAsJsonAsync(root + "/me/punches", input))).GetProperty("id").GetGuid());
        Assert.Empty((await GetAsync(otherClient, root + "/me/overview")).GetProperty("punches").EnumerateArray());

        var shift = (await GetAsync(admin, root + "/admin/shifts/definitions")).EnumerateArray().Single(row => row.GetProperty("code").GetString() == "HC").GetProperty("id").GetGuid();
        await ValueAsync(await admin.PostAsJsonAsync(root + "/admin/timeline/assign-batch", new { shiftId = shift, employeeIds = new[] { employee, employeeTwo }, start = workDay, end = workDay }));
        foreach (var mode in new[] { "day", "week", "month", "year" })
        {
            var timeline = await GetAsync(employeeClient, root + $"/me/schedule?mode={mode}&anchorDate={workDay:yyyy-MM-dd}");
            Assert.Equal(employee, Assert.Single(timeline.GetProperty("employees").EnumerateArray()).GetProperty("id").GetGuid());
        }
        await ValueAsync(await admin.PostAsJsonAsync(root + "/admin/attendance/import-punches", new { rows = new[]
        {
            new { employeeCode = "HRM-01", punchedAt = $"{workDay:yyyy-MM-dd}T08:00:00+07:00", direction = "In" },
            new { employeeCode = "HRM-01", punchedAt = $"{workDay:yyyy-MM-dd}T17:30:00+07:00", direction = "Out" },
            new { employeeCode = "HRM-02", punchedAt = $"{workDay:yyyy-MM-dd}T08:00:00+07:00", direction = "In" },
            new { employeeCode = "HRM-02", punchedAt = $"{workDay:yyyy-MM-dd}T17:30:00+07:00", direction = "Out" },
        }}));

        foreach (var (id, code) in new[] { (employee, "HD-01"), (employeeTwo, "HD-02") })
        {
            await ValueAsync(await admin.PostAsJsonAsync(root + "/admin/contracts", new { employeeId = id, contractNumber = code,
                contractType = "Indefinite", signedDate = start, effectiveFrom = start, baseSalary = 25_000_000, insuranceSalary = 10_000_000,
                taxMethod = "Progressive", status = "Active" }));
        }
        await ValueAsync(await admin.PutAsJsonAsync(root + $"/admin/insurance/profiles/{employee}",
            new { status = "Participating", expectedRevision = 0 }));
        await ValueAsync(await admin.PutAsJsonAsync(root + $"/admin/insurance/profiles/{employeeTwo}",
            new { status = "Suspended", expectedRevision = 0 }));
        var policy = (await ValueAsync(await admin.PostAsJsonAsync(root + "/admin/welfare/policies", new
        { code = "WELFARE", name = "Hỗ trợ hiếu hỉ", amount = 750_000, payoutMode = "Payroll", isTaxExempt = true, isActive = true }))).GetGuid();
        var welfare = (await ValueAsync(await employeeClient.PostAsJsonAsync(root + "/me/requests", new
        { kind = "Welfare", subject = "Hỗ trợ hiếu hỉ", benefitPolicyId = policy, startDate = workDay, endDate = workDay, quantity = 1 }))).GetGuid();
        await ValueAsync(await admin.PutAsJsonAsync(root + $"/admin/requests/{welfare}/review", new { decision = "Approved", expectedRevision = 1 }));

        var attendance = (await ValueAsync(await admin.PostAsJsonAsync(root + "/admin/attendance/periods", new { startDate = start, standardDays = 1 }))).GetGuid();
        await ValueAsync(await admin.PutAsJsonAsync(root + $"/admin/attendance/periods/{attendance}/lock", new { expectedRevision = 1 }));
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync(root + $"/admin/attendance/periods/{attendance}/recalculate", new { expectedRevision = 1 })).StatusCode);
        await ValueAsync(await employeeClient.PostAsync(root + $"/me/timesheets/{attendance}/confirm", null));
        var confirmed = Assert.Single((await GetAsync(employeeClient, root + $"/me/timesheets/{attendance}")).EnumerateArray());
        Assert.Equal(JsonValueKind.String, confirmed.GetProperty("confirmedAtUtc").ValueKind);
        var payroll = (await ValueAsync(await admin.PostAsJsonAsync(root + "/admin/payroll/periods", new { attendancePeriodId = attendance, payDate = today }))).GetGuid();
        Assert.Empty((await GetAsync(employeeClient, root + "/me/payslips")).EnumerateArray());
        await ValueAsync(await admin.PutAsJsonAsync(root + $"/admin/payroll/periods/{payroll}/status", new { action = "approve", expectedRevision = 1 }));
        var slip = Assert.Single((await GetAsync(employeeClient, root + "/me/payslips")).EnumerateArray());
        Assert.Equal("HRM-01", slip.GetProperty("employeeCode").GetString());
        Assert.Equal(750_000, slip.GetProperty("welfarePay").GetDecimal());
        Assert.Equal(25_750_000, slip.GetProperty("gross").GetDecimal());
        var contributions = await GetAsync(admin, root + $"/admin/insurance/monthly-contributions/{payroll}");
        Assert.Equal(2, contributions.GetArrayLength());
        Assert.Equal(800_000, contributions[0].GetProperty("employeeSocial").GetDecimal());
        Assert.Equal(0, contributions[1].GetProperty("employeeSocial").GetDecimal());
        Assert.Equal(HttpStatusCode.NotFound, (await otherClient.GetAsync(root + $"/me/payslips/{slip.GetProperty("id").GetGuid()}")).StatusCode);
        Assert.Equal(2, (await GetAsync(admin, root + $"/admin/payroll/periods/{payroll}/payslips")).GetArrayLength());
        Assert.Equal(2, (await GetAsync(admin, root + "/admin/dashboard")).GetProperty("headcount").GetInt32());

        var declaration = (await ValueAsync(await admin.PostAsJsonAsync(root + "/admin/insurance/declarations", new
        { employeeId = employee, effectiveDate = today, action = "IncreaseNew", newSalary = 10_000_000, reason = "Đăng ký tham gia mới" }))).GetGuid();
        var createDrafts = (await ValueAsync(await admin.PostAsJsonAsync(root + "/admin/insurance/declarations/suggest-14days", new
        { attendancePeriodId = attendance }))).GetInt32();
        Assert.Equal(0, createDrafts);
        await ValueAsync(await admin.PutAsJsonAsync(root + $"/admin/insurance/declarations/{declaration}/status", new { status = "Submitted", expectedRevision = 1 }));
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync(root + $"/admin/insurance/declarations/{declaration}/status",
            new { status = "Accepted", expectedRevision = 1 })).StatusCode);
        await ValueAsync(await admin.PutAsJsonAsync(root + $"/admin/insurance/declarations/{declaration}/status", new { status = "Accepted", expectedRevision = 2 }));
        var accepted = Assert.Single((await GetAsync(admin, root + "/admin/insurance/declarations")).EnumerateArray());
        Assert.Equal("Accepted", accepted.GetProperty("status").GetString());
    }
}
