namespace OnePortal.Tests.Hrm.Integration.Fixtures;

using OnePortal.Testing.Fixtures;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OnePortal.Domain.Entities.Tenancy;
using Xunit;

internal static class HrmApiTestData
{
    internal static Task<bool> AddMemberAsync(PostgresApiFixture fixture, Guid tenantId, Guid userId) => fixture.WithTenantDatabaseAsync(tenantId, "hrm", async db =>
    {
        db.TenantMemberships.Add(TenantMembership.Create(tenantId, userId, "hrm", "User"));
        return await db.SaveChangesAsync() > 0;
    });

    internal static string NewKey() => "hrm-" + Guid.NewGuid().ToString("N")[..12];
    internal static string Root(string key) => $"/t/{key}/api/v1/hrm";

    internal static async Task<Guid> CreateTenantAsync(HttpClient admin, string key, string adminEmail) =>
        (await ValueAsync(await admin.PostAsJsonAsync("/api/v1/platform/tenants", new { key, name = "HRM Integration", applications = new[] { "hrm" }, adminEmail })))
        .GetProperty("tenant").GetProperty("id").GetGuid();

    internal static async Task<Guid> SaveEmployeeAsync(HttpClient admin, string root, Guid branchId, Guid departmentId, Guid positionId,
        Guid userId, string workEmail, string employeeCode, DateOnly hireDate) =>
        (await ValueAsync(await admin.PostAsJsonAsync(root + "/admin/employees",
            new { employeeCode, fullName = "HRM " + employeeCode, workEmail, branchId, departmentId, positionId, userId, status = "Active", hireDate }))).GetGuid();

    internal static async Task<JsonElement> GetAsync(HttpClient client, string url) => await ValueAsync(await client.GetAsync(url));

    internal static async Task<JsonElement> ValueAsync(HttpResponseMessage response)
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
