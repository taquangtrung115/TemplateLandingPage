namespace OnePortal.Tests.Hrm.Integration.Api.Workflows;

using OnePortal.Testing.Fixtures;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OnePortal.Domain.Entities.Tenancy;
using Xunit;
using static OnePortal.Tests.Hrm.Integration.Fixtures.HrmApiTestData;

[Collection(PostgresApiCollection.Name)]
public sealed class RecruitingAndApprovalsIntegrationTests(PostgresApiFixture fixture)
{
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
        await AddMemberAsync(fixture, tenantId, worker.Id);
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
        using var invalidScore = await staff.PutAsJsonAsync(root + $"/me/appraisals/{reviewId}", new
        {
            expectedRevision = 1, scores = new[] { new { code = "QUALITY", score = 6 }, new { code = "DELIVERY", score = 5 } }
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidScore.StatusCode);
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
}
