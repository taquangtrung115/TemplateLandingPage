namespace OnePortal.Tests.Restaurant.Integration.Api.Reservations;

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
using static OnePortal.Tests.Restaurant.Integration.Fixtures.RestaurantApiTestData;

[Collection(PostgresApiCollection.Name)]
public sealed class ReservationIntegrationTests(PostgresApiFixture fixture)
{
    [Fact]
    public async Task ReservationSearchAndGuestAvailabilityUseCurrentWorkspaceAndRequestedSlot()
    {
        var owner = await fixture.AddUserAsync("User", isPlatformAdmin: true);
        using var admin = fixture.CreateClientFor(owner.Id, "User");
        using var guest = fixture.CreateAnonymousClient();
        var root = await CreateWorkspaceAsync(admin, owner.Email);
        var other = await CreateWorkspaceAsync(admin, owner.Email);
        var catalog = await GetAsync(admin, root + "/admin/catalog");
        var tables = catalog.GetProperty("tables").EnumerateArray().Where(row => row.GetProperty("isActive").GetBoolean()).ToArray();
        var guests = tables.Max(row => row.GetProperty("seats").GetInt32());
        var date = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)).AddDays(2);
        var key = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        const string bookingName = "Minh Test";
        const string bookingPhone = "0912-345-678";
        object Reservation(int startMinute) => new
        {
            requestId = Guid.NewGuid(), trackingKey = key, name = bookingName, phone = bookingPhone, date, startMinute, guests
        };

        string? code = null;
        foreach (var table in tables.Where(row => row.GetProperty("seats").GetInt32() == guests))
        {
            var created = await SendAsync(guest, HttpMethod.Post, root + "/reservations", Reservation(1080));
            code = created.GetProperty("code").GetString()!;
            var found = await GetAsync(admin, root + $"/admin/reservations?search={code}&status=Pending");
            var id = found.GetProperty("items").EnumerateArray().Should().ContainSingle().Which.GetProperty("id").GetGuid();
            await SendAsync(admin, HttpMethod.Put, root + $"/admin/reservations/{id}", new
            { status = "Confirmed", expectedStatus = "Pending", diningTableId = table.GetProperty("id").GetGuid() });
        }

        foreach (var search in new[] { "minh test", "0912345678", code! })
        {
            var found = await GetAsync(admin, root + "/admin/reservations?status=Confirmed&search=" + Uri.EscapeDataString(search));
            found.GetProperty("items").EnumerateArray().Should().Contain(row => row.GetProperty("code").GetString() == code);
        }
        foreach (var query in new[] { root + "/admin/reservations?search=%25", other + $"/admin/reservations?search={code}",
            root + $"/admin/reservations?search={code}&date={date.AddDays(1):yyyy-MM-dd}" })
            (await GetAsync(admin, query)).GetProperty("items").GetArrayLength().Should().Be(0);
        using var unauthorized = await guest.GetAsync(root + $"/admin/reservations?search={code}");
        unauthorized.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        using var full = await ApiTestJson.SendJsonAsync(guest, HttpMethod.Post, root + "/reservations", Reservation(1080));
        full.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var earlier = await SendAsync(guest, HttpMethod.Post, root + "/reservations", Reservation(900));
        earlier.GetProperty("status").GetString().Should().Be("Pending");
    }

    [Fact]
    public async Task FloorRejectsBookingOverlapAndSerializesWalkInsOnTheSameTable()
    {
        var owner = await fixture.AddUserAsync("User", isPlatformAdmin: true);
        using var admin = fixture.CreateClientFor(owner.Id, "User");
        using var guest = fixture.CreateAnonymousClient();
        var root = await CreateWorkspaceAsync(admin, owner.Email);
        var key = root.Split('/')[2];
        var tenantId = await fixture.WithDatabaseAsync(db => db.Tenants.Where(row => row.Key == key).Select(row => row.Id).SingleAsync());
        var now = new DateTimeOffset(2026, 11, 29, 11, 0, 0, TimeSpan.FromHours(7));
        var actor = new RequestActor();
        actor.Initialize(owner.Id, true, "Admin");
        var tableId = await fixture.WithTenantDatabaseAsync(tenantId, "restaurant", async db =>
        {
            var profile = await db.RestaurantProfiles.SingleAsync();
            profile.OpensAtMinute = 600;
            profile.ClosesAtMinute = 1320;
            var table = await db.RestaurantDiningTables.FirstAsync(row => row.IsActive && row.Seats >= 2);
            db.RestaurantReservations.Add(new TableReservation
            {
                Code = "BN-ABCDEF123456", RequestId = Guid.NewGuid(), TrackingHash = new string('1', 64),
                Name = "Đoàn đặt trước", DiningTableId = table.Id, Guests = 2, Status = ReservationStatus.Confirmed,
                StartsAtUtc = now.AddMinutes(30).UtcDateTime, EndsAtUtc = now.AddMinutes(90).UtcDateTime, CreatedAtUtc = now.UtcDateTime,
            });
            await db.SaveChangesAsync();
            return table.Id;
        });
        (await guest.GetAsync(root + "/admin/floor")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var floor = await GetAsync(admin, root + "/admin/floor");
        floor.GetProperty("tables").EnumerateArray().Should().Contain(row => row.GetProperty("id").GetGuid() == tableId);

        Task<Result<ReservationView>> Seat(SeatWalkInInput input) =>
            fixture.WithTenantDatabaseAsync(tenantId, "restaurant", db => new RestaurantStore(db, actor, new FixedClock(now)).SeatWalkInAsync(input, default));

        var request = new SeatWalkInInput(Guid.NewGuid(), tableId, "Khách đến trực tiếp", 2, 15);
        (await Seat(request with { Minutes = 60 })).Error.Code.Should().Be("Restaurant.Conflict");
        var competing = request with { RequestId = Guid.NewGuid() };
        var claims = await Task.WhenAll(Seat(request), Seat(competing));
        var seated = claims.Single(result => result.IsSuccess).Value;
        seated.IsWalkIn.Should().BeTrue();
        claims.Single(result => result.IsFailure).Error.Code.Should().Be("Restaurant.Conflict");
        (await Seat(claims[0].IsSuccess ? request : competing)).Value.Id.Should().Be(seated.Id);

        var release = await SendAsync(admin, HttpMethod.Put, root + $"/admin/reservations/{seated.Id}",
            new { status = "Completed", expectedStatus = "Seated", expectedDiningTableId = tableId });
        release.GetProperty("status").GetString().Should().Be("Completed");
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    [Fact]
    public async Task GuestReservation_CanBeTrackedAndOnlyOneRequestCanClaimAnOverlappingTable()
    {
        var owner = await fixture.AddUserAsync("User", isPlatformAdmin: true);
        using var admin = fixture.CreateClientFor(owner.Id, "User");
        using var guest = fixture.CreateAnonymousClient();
        var root = await CreateWorkspaceAsync(admin, owner.Email);
        var other = await CreateWorkspaceAsync(admin, owner.Email);
        using var access = await guest.GetAsync(root + "/admin/catalog");
        access.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        using var unscoped = await guest.GetAsync("/api/v1/restaurant/menu");
        unscoped.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var catalog = await GetAsync(admin, root + "/admin/catalog");
        var otherCatalog = await GetAsync(admin, other + "/admin/catalog");
        catalog.GetProperty("ingredients").GetArrayLength().Should().Be(10);
        var table = catalog.GetProperty("tables")[0].GetProperty("id").GetGuid();
        var outsideTable = otherCatalog.GetProperty("tables")[0].GetProperty("id").GetGuid();
        var date = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)).AddDays(2);
        var key = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var input = new { requestId = Guid.NewGuid(), trackingKey = key, name = "Khách thử", phone = "0912345678", date, startMinute = 1080, guests = 3 };
        var first = await SendAsync(guest, HttpMethod.Post, root + "/reservations", input);
        var replay = await SendAsync(guest, HttpMethod.Post, root + "/reservations", input);
        replay.GetProperty("code").GetString().Should().Be(first.GetProperty("code").GetString());
        using var changedReplay = await guest.PostAsJsonAsync(root + "/reservations", new
        {
            input.requestId, input.trackingKey, input.name, input.phone, input.date, input.startMinute, guests = 4
        });
        changedReplay.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var second = await SendAsync(guest, HttpMethod.Post, root + "/reservations", new
        {
            input.trackingKey, input.name, input.phone, input.date, input.startMinute, input.guests,
            requestId = Guid.NewGuid()
        });
        var results = await GetAsync(admin, root + "/admin/reservations?date=" + date.ToString("yyyy-MM-dd"));
        var list = results.GetProperty("items").EnumerateArray().ToArray();
        list.Should().HaveCount(2);
        var firstId = list.Single(row => row.GetProperty("code").GetString() == first.GetProperty("code").GetString()).GetProperty("id").GetGuid();
        var secondId = list.Single(row => row.GetProperty("code").GetString() == second.GetProperty("code").GetString()).GetProperty("id").GetGuid();
        var confirm = new { status = "Confirmed", expectedStatus = "Pending", diningTableId = table };
        var wrongTable = new { confirm.status, confirm.expectedStatus, diningTableId = outsideTable };
        using var invalid = await ApiTestJson.SendJsonAsync(admin, HttpMethod.Put, root + $"/admin/reservations/{firstId}", wrongTable);
        invalid.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var attempts = await Task.WhenAll(
            ApiTestJson.SendJsonAsync(admin, HttpMethod.Put, root + $"/admin/reservations/{firstId}", confirm),
            ApiTestJson.SendJsonAsync(admin, HttpMethod.Put, root + $"/admin/reservations/{secondId}", confirm));
        using var firstAttempt = attempts[0];
        using var secondAttempt = attempts[1];
        attempts.Select(response => response.StatusCode).Should().BeEquivalentTo([HttpStatusCode.OK, HttpStatusCode.Conflict]);
        var winner = (firstAttempt.IsSuccessStatusCode ? first : second).GetProperty("code").GetString();
        var tracked = await SendAsync(guest, HttpMethod.Post, root + "/reservations/track", new { code = winner, trackingKey = key });
        tracked.GetProperty("status").GetString().Should().Be("Confirmed");
        tracked.TryGetProperty("phone", out _).Should().BeFalse();
        using var crossScope = await ApiTestJson.SendJsonAsync(guest, HttpMethod.Post, other + "/reservations/track", new { code = winner, trackingKey = key });
        crossScope.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var blockedId = firstAttempt.IsSuccessStatusCode ? secondId : firstId;
        var available = await GetAsync(admin, root + $"/admin/reservations/{blockedId}/available-tables");
        available.EnumerateArray().Should().NotContain(row => row.GetProperty("id").GetGuid() == table);
    }
}
