namespace OnePortal.Tests.Hrm.Integration.Api.Requests;

using OnePortal.Testing.Fixtures;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OnePortal.Domain.Entities.Tenancy;
using Xunit;
using static OnePortal.Tests.Hrm.Integration.Fixtures.HrmApiTestData;

[Collection(PostgresApiCollection.Name)]
public sealed class LeaveRequestsIntegrationTests(PostgresApiFixture fixture)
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
        await AddMemberAsync(fixture, tenant, lead.Id);
        await AddMemberAsync(fixture, tenant, worker.Id);
        await AddMemberAsync(fixture, tenant, replacement.Id);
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
}
