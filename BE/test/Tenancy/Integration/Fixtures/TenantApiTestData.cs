namespace OnePortal.Tests.Tenancy.Integration.Fixtures;

using OnePortal.Testing.Fixtures;
using System.Net;
using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using OnePortal.Domain.Entities.Quoting;
using OnePortal.Domain.Entities.Tenancy;
using OnePortal.Persistence.Initialization;
using OnePortal.Application.Services.Tenancy;
using OnePortal.Persistence;
using Xunit;

internal static class TenantApiTestData
{
    internal static string Root((Guid Id, string Key) tenant, string appKey) => $"/t/{tenant.Key}/api/v1/{appKey}";
    internal static object Product(string code, string name) => new { code, name, unit = "Unit", price = 10m, isActive = true, category = "Chung" };
    internal static async Task<Guid> ProductAsync(HttpClient client, string root, string code, string name)
    {
        using var response = await ApiTestJson.SendJsonAsync(client, HttpMethod.Post, root + "/products", Product(code, name));
        response.StatusCode.Should().Be(HttpStatusCode.Created); return (await ValueAsync(response)).GetGuid();
    }
    internal static async Task<(Guid Id, string Key)> CreateAsync(HttpClient client, string adminEmail, params string[] applications)
    {
        var key = "company-" + Guid.NewGuid().ToString("N");
        using var response = await ApiTestJson.SendJsonAsync(client, HttpMethod.Post, "/api/v1/platform/tenants", new { key, name = key, applications, adminEmail });
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var tenant = (await ValueAsync(response)).GetProperty("tenant");
        tenant.GetProperty("applications").EnumerateArray().Should().OnlyContain(application => application.GetProperty("provisioningStatus").GetString() == "Ready");
        return (tenant.GetProperty("id").GetGuid(), key);
    }
    internal static async Task<JsonElement> ValueAsync(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync()); return document.RootElement.GetProperty("value").Clone();
    }
}
