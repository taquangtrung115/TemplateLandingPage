namespace OnePortal.Tests.Hrm.Integration.Api.Employees;

using OnePortal.Testing.Fixtures;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OnePortal.Domain.Entities.Tenancy;
using Xunit;
using static OnePortal.Tests.Hrm.Integration.Fixtures.HrmApiTestData;

[Collection(PostgresApiCollection.Name)]
public sealed class EmployeeAccountsIntegrationTests(PostgresApiFixture fixture)
{
    [Fact]
    public async Task EmployeeAccount_CanBeUnlinkedAndReassignedWithinTheWorkspace()
    {
        var owner = await fixture.AddUserAsync(isPlatformAdmin: true);
        var original = await fixture.AddUserAsync();
        var replacement = await fixture.AddUserAsync();
        using var admin = fixture.CreateClientFor(owner.Id, "User");
        var key = NewKey();
        var tenant = await CreateTenantAsync(admin, key, owner.Email);
        await AddMemberAsync(fixture, tenant, original.Id);
        await AddMemberAsync(fixture, tenant, replacement.Id);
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
}
