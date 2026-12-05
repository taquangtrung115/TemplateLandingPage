namespace OnePortal.Tests.Restaurant.Integration.Fixtures;

using OnePortal.Testing.Fixtures;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OnePortal.Application.Services.Tenancy;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Restaurant.Reservations;
using OnePortal.Domain.Entities.Restaurant;
using OnePortal.Persistence.Repositories.Restaurant;
using Xunit;

internal static class RestaurantApiTestData
{
    internal static async Task<string> CreateWorkspaceAsync(HttpClient admin, string adminEmail)
    {
        var key = "restaurant-" + Guid.NewGuid().ToString("N");
        var tenant = await SendAsync(admin, HttpMethod.Post, "/api/v1/platform/tenants",
            new { key, name = "Bếp Than", applications = new[] { "restaurant" }, adminEmail });
        tenant.GetProperty("tenant").GetProperty("applications")[0].GetProperty("provisioningStatus").GetString().Should().Be("Ready");
        return "/t/" + key + "/api/v1/restaurant";
    }

    internal static async Task<JsonElement> GetAsync(HttpClient client, string url)
    {
        using var response = await client.GetAsync(url);
        return await ValueAsync(response);
    }

    internal static async Task<JsonElement> SendAsync(HttpClient client, HttpMethod method, string url, object payload)
    {
        using var response = await ApiTestJson.SendJsonAsync(client, method, url, payload);
        return await ValueAsync(response);
    }

    internal static async Task<JsonElement> ValueAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        response.IsSuccessStatusCode.Should().BeTrue(text);
        using var result = JsonDocument.Parse(text);
        return result.RootElement.GetProperty("value").Clone();
    }
}
