namespace OnePortal.IntegrationTests;

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OnePortal.Domain.Entities.Tenancy;
using Xunit;

[Collection(PostgresApiCollection.Name)]
public sealed class HrmFlowIntegrationTests(PostgresApiFixture fixture)
{
    [Fact]
    public async Task ProxyLeaveUsesPinnedApprovalFlowAndDebitsOnlyTheCompensatoryBalance()
    {
        var owner = await fixture.AddUserAsync(isPlatformAdmin: true);
        var lead = await fixture.AddUserAsync();
        var worker = await fixture.AddUserAsync();
        var replacement = await fixture.AddUserAsync();
        using var admin = fixture.CreateClientFor(owner.Id, "User");
        using var manager = fixture.CreateClientFor(lead.Id, "User");
        using var staff = fixture.CreateClientFor(worker.Id, "User");
        using var newApprover = fixture.CreateClientFor(replacement.Id, "User");
        var key = NewKey();
        var tenant = await CreateTenantAsync(admin, key, owner.Email);
        await AddMemberAsync(tenant, lead.Id);
        await AddMemberAsync(tenant, worker.Id);
        await AddMemberAsync(tenant, replacement.Id);
        var root = Root(key);
        var org = await GetAsync(admin, root + "/admin/org");
        var branchId = org.GetProperty("branches")[0].GetProperty("id").GetGuid();
        var departmentId = org.GetProperty("departments")[0].GetProperty("id").GetGuid();
        var positionId = org.GetProperty("positions")[0].GetProperty("id").GetGuid();
        var day = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5));
        var employeeId = await SaveEmployeeAsync(admin, root, branchId, departmentId, positionId, worker.Id, worker.Email, "H-STAFF", day.AddDays(-20));
        var managerId = await SaveEmployeeAsync(admin, root, branchId, departmentId, positionId, lead.Id, lead.Email, "H-LEAD", day.AddDays(-20));
        var replacementId = await SaveEmployeeAsync(admin, root, branchId, departmentId, positionId,
            replacement.Id, replacement.Email, "H-REPLACEMENT", day.AddDays(-20));
        await fixture.WithTenantDatabaseAsync(tenant, "hrm", async db =>
        {
            var employee = await db.HrmEmployees.SingleAsync(row => row.Id == employeeId);
            employee.ManagerId = managerId;
            return await db.SaveChangesAsync();
        });
        await ValueAsync(await admin.PutAsJsonAsync(root + "/admin/leaves/policy", new
        {
            resetMonth = 1, resetDay = 1, annualDays = 12, carryoverLimit = 3, allowProxyRequests = true, expectedRevision = 0,
            approvalFlows = new[] { new { kind = "Leave", stages = new[] {
                new { name = "Quản lý trực tiếp", approver = "Manager", dueHours = 1 },
                new { name = "HR kiểm tra", approver = "HR", dueHours = 36 }
            } } }
        }));
        await ValueAsync(await admin.PutAsJsonAsync(root + $"/admin/leaves/balances/{employeeId}",
            new { year = day.Year, entitledDays = 12, compensatoryEntitledDays = 2, expectedRevision = 0 }));
        var shiftId = (await GetAsync(admin, root + "/admin/shifts/definitions")).EnumerateArray()
            .Single(row => row.GetProperty("code").GetString() == "HC").GetProperty("id").GetGuid();
        await ValueAsync(await admin.PostAsJsonAsync(root + "/admin/timeline/assign-batch",
            new { shiftId, employeeIds = new[] { employeeId }, start = day, end = day }));
        var proxyPath = root + $"/admin/employees/{employeeId}/requests";
        var input = new { kind = "Leave", leaveType = "Compensatory", subject = "Nghỉ bù", startDate = day, endDate = day };
        Assert.Equal(HttpStatusCode.Forbidden, (await staff.PostAsJsonAsync(proxyPath, input)).StatusCode);
        var requestId = (await ValueAsync(await admin.PostAsJsonAsync(proxyPath, input))).GetGuid();
        var review = root + $"/admin/requests/{requestId}/review";
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync(review, new { decision = "Approved", expectedRevision = 1 })).StatusCode);
        Assert.Empty((await GetAsync(staff, root + "/me/approvals")).EnumerateArray());
        Assert.Equal(requestId, Assert.Single((await GetAsync(manager, root + "/me/approvals")).EnumerateArray()).GetProperty("id").GetGuid());
        Assert.Equal(requestId, Assert.Single((await GetAsync(manager, root + "/me/approvals?deadline=DueSoon")).EnumerateArray()).GetProperty("id").GetGuid());
        var expiredDeadline = DateTime.UtcNow.AddHours(-1);
        await fixture.WithTenantDatabaseAsync(tenant, "hrm", async db =>
        {
            var request = await db.HrmRequests.SingleAsync(row => row.Id == requestId);
            request.ApprovalDueAtUtc = expiredDeadline;
            return await db.SaveChangesAsync();
        });
        Assert.True(Assert.Single((await GetAsync(manager, root + "/me/approvals?deadline=Overdue")).EnumerateArray())
            .GetProperty("approvalOverdue").GetBoolean());
        await ValueAsync(await admin.PutAsJsonAsync(root + "/admin/leaves/policy", new
        {
            resetMonth = 1, resetDay = 1, annualDays = 12, carryoverLimit = 3, allowProxyRequests = false, expectedRevision = 1,
            approvalFlows = Array.Empty<object>()
        }));
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.PostAsJsonAsync(proxyPath, input)).StatusCode);
        var managerReview = root + $"/me/approvals/{requestId}";
        Assert.Equal(HttpStatusCode.NotFound, (await staff.PutAsJsonAsync(managerReview, new { decision = "Approved", expectedRevision = 1 })).StatusCode);
        await ValueAsync(await admin.PutAsJsonAsync(root + $"/admin/requests/{requestId}/approver",
            new { employeeId = replacementId, reason = "Quản lý cũ nghỉ phép", expectedRevision = 1 }));
        Assert.True(Assert.Single((await GetAsync(newApprover, root + "/me/approvals?deadline=Overdue")).EnumerateArray())
            .GetProperty("approvalOverdue").GetBoolean());
        Assert.Equal(HttpStatusCode.NotFound, (await manager.PutAsJsonAsync(managerReview, new { decision = "Approved", expectedRevision = 2 })).StatusCode);
        await ValueAsync(await newApprover.PutAsJsonAsync(managerReview, new { decision = "Approved", expectedRevision = 2 }));
        var hrStep = Assert.Single((await GetAsync(admin, root + "/admin/requests?kind=Leave")).EnumerateArray());
        Assert.Equal("HR kiểm tra", hrStep.GetProperty("approvalStage").GetString());
        Assert.True(hrStep.GetProperty("approvalDueAtUtc").GetDateTime() >= DateTime.UtcNow.AddHours(35));
        var balance = root + $"/admin/leaves/balances?year={day.Year}";
        Assert.Equal(0, Assert.Single((await GetAsync(admin, balance)).EnumerateArray()).GetProperty("compensatoryUsedDays").GetDecimal());
        await ValueAsync(await admin.PutAsJsonAsync(review, new { decision = "Approved", expectedRevision = 3 }));
        Assert.Equal(0, Assert.Single((await GetAsync(admin, balance)).EnumerateArray()).GetProperty("compensatoryUsedDays").GetDecimal());
        await ValueAsync(await admin.PutAsJsonAsync(review, new { decision = "Approved", expectedRevision = 4 }));
        var final = Assert.Single((await GetAsync(admin, balance)).EnumerateArray());
        Assert.Equal(1, final.GetProperty("compensatoryUsedDays").GetDecimal());
        Assert.Equal(0, final.GetProperty("usedDays").GetDecimal());
    }

    [Fact]
    public async Task EmployeeAccount_CanBeUnlinkedAndReassignedWithinTheWorkspace()
    {
        var owner = await fixture.AddUserAsync(isPlatformAdmin: true);
        var original = await fixture.AddUserAsync();
        var replacement = await fixture.AddUserAsync();
        using var admin = fixture.CreateClientFor(owner.Id, "User");
        var key = NewKey();
        var tenant = await CreateTenantAsync(admin, key, owner.Email);
        await AddMemberAsync(tenant, original.Id);
        await AddMemberAsync(tenant, replacement.Id);
        var root = Root(key);
        var organization = await GetAsync(admin, root + "/admin/org");
        var branchId = organization.GetProperty("branches")[0].GetProperty("id").GetGuid();
        var departmentId = organization.GetProperty("departments")[0].GetProperty("id").GetGuid();
        var positionId = organization.GetProperty("positions")[0].GetProperty("id").GetGuid();
        var hireDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-2));
        var employee = await SaveEmployeeAsync(admin, root, branchId, departmentId, positionId, original.Id, original.Email, "HRM-LINK", hireDate);
        var path = root + $"/admin/employees/{employee}";
        object Input(Guid? userId, int expectedRevision) => new
        { employeeCode = "HRM-LINK", fullName = "Integration employee", workEmail = original.Email, branchId, departmentId, positionId, userId, status = "Active", hireDate, expectedRevision };
        var members = (await GetAsync(admin, root + "/admin/org")).GetProperty("members").EnumerateArray().ToArray();
        Assert.Equal(employee, members.Single(row => row.GetProperty("id").GetGuid() == original.Id).GetProperty("employeeId").GetGuid());
        await ValueAsync(await admin.PutAsJsonAsync(path, Input(null, 1)));
        Assert.Equal(JsonValueKind.Null, (await GetAsync(admin, path)).GetProperty("userId").ValueKind);
        await ValueAsync(await admin.PutAsJsonAsync(path, Input(replacement.Id, 2)));
        Assert.Equal(replacement.Id, (await GetAsync(admin, path)).GetProperty("userId").GetGuid());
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

        await AddMemberAsync(tenantId, worker.Id);
        await AddMemberAsync(tenantId, other.Id);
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

    [Fact]
    public async Task RecruitingAndParallelVehicleApprovalsUseRealTenantData()
    {
        var owner = await fixture.AddUserAsync(isPlatformAdmin: true);
        var worker = await fixture.AddUserAsync();
        using var admin = fixture.CreateClientFor(owner.Id, "User");
        using var staff = fixture.CreateClientFor(worker.Id, "User");
        using var guest = fixture.CreateAnonymousClient();
        var key = NewKey();
        var tenantId = await CreateTenantAsync(admin, key, owner.Email);
        await AddMemberAsync(tenantId, worker.Id);
        var root = Root(key);
        var org = await GetAsync(admin, root + "/admin/org");
        var branchId = org.GetProperty("branches")[0].GetProperty("id").GetGuid();
        var departmentId = org.GetProperty("departments")[0].GetProperty("id").GetGuid();
        var positionId = org.GetProperty("positions")[0].GetProperty("id").GetGuid();
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        var workerEmployeeId = await SaveEmployeeAsync(admin, root, branchId, departmentId, positionId, worker.Id, worker.Email, "HR-OPS", today);
        var criteria = new[]
        {
            new { code = "QUALITY", title = "Chất lượng", weight = 60, maxScore = 5 },
            new { code = "DELIVERY", title = "Tiến độ", weight = 40, maxScore = 10 },
        };
        var cycleId = (await ValueAsync(await admin.PostAsJsonAsync(root + "/admin/appraisals/cycles", new
        { name = "Kỳ đánh giá kiểm thử", startDate = today, endDate = today, dueDate = today.AddDays(20), status = "Open", criteria }))).GetGuid();
        var reviewId = (await ValueAsync(await admin.PostAsJsonAsync(root + "/admin/appraisals/reviews", new { cycleId, employeeId = workerEmployeeId }))).GetGuid();
        await ValueAsync(await staff.PutAsJsonAsync(root + $"/me/appraisals/{reviewId}", new
        {
            expectedRevision = 1, scores = new[] { new { code = "QUALITY", score = 4 }, new { code = "DELIVERY", score = 5 } }
        }));
        var selfAssessment = Assert.Single((await GetAsync(staff, root + "/me/appraisals")).EnumerateArray());
        Assert.Equal(68, selfAssessment.GetProperty("selfScore").GetDecimal());
        Assert.Equal(JsonValueKind.Null, selfAssessment.GetProperty("managerScore").ValueKind);
        await ValueAsync(await admin.PutAsJsonAsync(root + $"/admin/appraisals/reviews/{reviewId}", new
        {
            expectedRevision = 2, finalize = true, feedback = "Hoàn tất", scores = new[] { new { code = "QUALITY", score = 5 }, new { code = "DELIVERY", score = 7 } }
        }));
        var finalAssessment = Assert.Single((await GetAsync(staff, root + "/me/appraisals")).EnumerateArray());
        Assert.Equal(88, finalAssessment.GetProperty("managerScore").GetDecimal());
        await ValueAsync(await admin.PostAsJsonAsync(root + "/admin/recruitment/jobs", new { slug = "hr-specialist", title = "HR specialist",
            description = "Run people operations", branchId, departmentId, status = "Published", deadline = today.AddDays(20) }));
        Assert.Equal("hr-specialist", Assert.Single((await GetAsync(guest, root + "/careers/jobs")).EnumerateArray()).GetProperty("slug").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await guest.GetAsync(root + "/careers/jobs?demo=true")).StatusCode);
        var candidate = (await ValueAsync(await guest.PostAsJsonAsync(root + "/careers/apply", new { slug = "hr-specialist", fullName = "Candidate Test",
            email = "candidate@example.test", phone = "0900000000", resumeUrl = "https://example.test/cv" }))).GetGuid();
        var expectedRevision = 1;
        foreach (var stage in new[] { "Screening", "Interview", "Offer" })
        {
            await ValueAsync(await admin.PutAsJsonAsync(root + $"/admin/recruitment/applications/{candidate}/stage", new
            { stage, interviewAt = DateTimeOffset.UtcNow.AddDays(2), expectedRevision = expectedRevision++ }));
        }
        await ValueAsync(await admin.PostAsJsonAsync(root + $"/admin/recruitment/applications/{candidate}/hire", new
        { employeeCode = "HR-NEW", hireDate = today.AddDays(5), probationEndDate = today.AddDays(35), probationSalary = 10_000_000, positionId, expectedRevision }));
        Assert.Equal("Draft", Assert.Single((await GetAsync(admin, root + "/admin/contracts")).EnumerateArray()).GetProperty("status").GetString());

        var vehicleId = (await ValueAsync(await admin.PostAsJsonAsync(root + "/admin/vehicles", new { code = "51A-001", name = "Xe kiểm thử", seats = 4, isActive = true }))).GetGuid();
        var bookings = new List<Guid>();
        foreach (var subject in new[] { "Cuộc họp A", "Cuộc họp B" })
            bookings.Add((await ValueAsync(await staff.PostAsJsonAsync(root + "/me/requests", new
            {
                kind = "Vehicle", subject, vehicleId, startDate = today.AddDays(1), endDate = today.AddDays(1),
                startTime = "08:00", endTime = "10:00", quantity = 0
            }))).GetGuid());
        var claim = (await ValueAsync(await staff.PostAsJsonAsync(root + "/me/requests", new
        { kind = "Insurance", subject = "Ốm đau nửa ngày", benefitType = "Sickness", startDate = today, endDate = today, quantity = .5m }))).GetGuid();
        await ValueAsync(await admin.PutAsJsonAsync(root + $"/admin/requests/{claim}/review", new
        { decision = "Approved", expectedRevision = 1, insuranceReferenceSalary = 24_000_000 }));
        var personalClaim = Assert.Single((await GetAsync(staff, root + "/me/requests?kind=Insurance")).EnumerateArray());
        Assert.Equal(375_000, personalClaim.GetProperty("approvedAmount").GetDecimal());

        var approvals = await Task.WhenAll(bookings.Select(id => admin.PutAsJsonAsync(root + $"/admin/requests/{id}/review", new { decision = "Approved", expectedRevision = 1 })));
        Assert.Single(approvals, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Single(approvals, response => response.StatusCode == HttpStatusCode.Conflict);
        var loser = approvals[0].StatusCode == HttpStatusCode.Conflict ? bookings[0] : bookings[1];
        await ValueAsync(await staff.PutAsJsonAsync(root + $"/me/requests/{loser}/cancel", new { expectedRevision = 1 }));
        var cancelled = Assert.Single((await GetAsync(staff, root + "/me/requests?kind=Vehicle&status=Cancelled")).EnumerateArray());
        Assert.Equal(loser, cancelled.GetProperty("id").GetGuid());
    }

    private Task<bool> AddMemberAsync(Guid tenantId, Guid userId) => fixture.WithTenantDatabaseAsync(tenantId, "hrm", async db =>
    {
        db.TenantMemberships.Add(TenantMembership.Create(tenantId, userId, "hrm", "User"));
        return await db.SaveChangesAsync() > 0;
    });

    private static string NewKey() => "hrm-" + Guid.NewGuid().ToString("N")[..12];
    private static string Root(string key) => $"/t/{key}/api/v1/hrm";

    private static async Task<Guid> CreateTenantAsync(HttpClient admin, string key, string adminEmail) =>
        (await ValueAsync(await admin.PostAsJsonAsync("/api/v1/platform/tenants", new { key, name = "HRM Integration", applications = new[] { "hrm" }, adminEmail })))
        .GetProperty("tenant").GetProperty("id").GetGuid();

    private static async Task<Guid> SaveEmployeeAsync(HttpClient admin, string root, Guid branchId, Guid departmentId, Guid positionId,
        Guid userId, string workEmail, string employeeCode, DateOnly hireDate) =>
        (await ValueAsync(await admin.PostAsJsonAsync(root + "/admin/employees",
            new { employeeCode, fullName = "HRM " + employeeCode, workEmail, branchId, departmentId, positionId, userId, status = "Active", hireDate }))).GetGuid();

    private static async Task<JsonElement> GetAsync(HttpClient client, string url) => await ValueAsync(await client.GetAsync(url));

    private static async Task<JsonElement> ValueAsync(HttpResponseMessage response)
    {
        using (response)
        {
            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.IsSuccessStatusCode, $"{response.RequestMessage?.Method} {response.RequestMessage?.RequestUri}: {(int)response.StatusCode} {body}");
            using var json = JsonDocument.Parse(body);
            return json.RootElement.GetProperty("value").Clone();
        }
    }
}
