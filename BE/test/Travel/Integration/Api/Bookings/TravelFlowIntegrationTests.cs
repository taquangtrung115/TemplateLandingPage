namespace OnePortal.Tests.Travel.Integration.Api.Bookings;

using OnePortal.Testing.Fixtures;

using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OnePortal.Domain.Entities.Travel;
using Xunit;

[Collection(PostgresApiCollection.Name)]
public sealed class TravelFlowIntegrationTests(PostgresApiFixture fixture)
{
    private const string Root = "/t/krung-travel/api/v1/travel";

    [Fact]
    public async Task TravelProtectsSeatsAndGuideIntervalsAcrossConcurrentBookings()
    {
        var owner = await fixture.AddUserAsync(isPlatformAdmin: true);
        using var admin = fixture.CreateClientFor(owner.Id, "User");
        using var guest = fixture.CreateAnonymousClient();

        var tenant = await CreateTenantAsync(admin, "krung-travel", owner.Email);
        Assert.Equal(9, await fixture.WithTenantDatabaseAsync(tenant, "travel", db => db.Database.SqlQueryRaw<int>(
            "SELECT count(*)::int AS \"Value\" FROM pg_tables WHERE schemaname = 'travel' AND rowsecurity").SingleAsync()));
        var anotherKey = "travel-empty-" + Guid.NewGuid().ToString("N")[..10];
        await CreateTenantAsync(admin, anotherKey, owner.Email);
        Assert.Empty((await GetAsync(guest, $"/t/{anotherKey}/api/v1/travel/tours")).GetProperty("items").EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, (await guest.GetAsync($"/t/{anotherKey}/api/v1/travel/tours/halong")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await guest.GetAsync("/api/v1/travel/tours")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync(Root + "/admin/bookings")).StatusCode);
        var verifySeed = await GetAsync(guest, Root + "/tours");
        Assert.Equal(8, verifySeed.GetProperty("total").GetInt32());
        var domestic = await GetAsync(guest, Root + "/tours?region=domestic");
        Assert.Equal(4, domestic.GetProperty("total").GetInt32());
        var upcoming = await GetAsync(guest, Root + "/tours?mode=Private&guests=2");
        Assert.Equal(4, upcoming.GetProperty("total").GetInt32());

        var halong = await GetAsync(guest, Root + "/tours/halong");
        var departures = halong.GetProperty("departures");
        var open = departures[0].GetProperty("id").GetGuid();
        Assert.Equal(0, departures[1].GetProperty("seats").GetInt32());
        var amount = halong.GetProperty("price").GetInt64() * 8;
        var staleQuote = Hold(open, null, 8, amount - 1);
        using var changedPrice = await guest.PostAsJsonAsync(Root + "/bookings", staleQuote);
        Assert.Equal(HttpStatusCode.Conflict, changedPrice.StatusCode);
        var first = Hold(open, null, 8, amount);
        var second = Hold(open, null, 8, amount);
        var bids = await Task.WhenAll(guest.PostAsJsonAsync(Root + "/bookings", first), guest.PostAsJsonAsync(Root + "/bookings", second));
        Assert.Single(bids, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Single(bids, response => response.StatusCode == HttpStatusCode.Conflict);
        var winnerIndex = bids[0].IsSuccessStatusCode ? 0 : 1;
        var winner = winnerIndex == 0 ? first : second;
        var booked = await ValueAsync(bids[winnerIndex]);
        var code = booked.GetProperty("code").GetString()!;
        var board = await GetAsync(admin, Root + "/admin/departure-readiness?days=30");
        var departure = board.GetProperty("items").EnumerateArray().Single(row => row.GetProperty("id").GetGuid() == open);
        Assert.Equal(8, departure.GetProperty("heldGuests").GetInt32());
        Assert.Equal(0, departure.GetProperty("confirmedGuests").GetInt32());
        var manifestPath = "/admin/departures/" + open + "/manifest";
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync(Root + manifestPath)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/t/{anotherKey}/api/v1/travel" + manifestPath)).StatusCode);
        Assert.Empty((await GetAsync(admin, Root + manifestPath)).GetProperty("groups").EnumerateArray());
        Assert.Equal(code, (await ValueAsync(await guest.PostAsJsonAsync(Root + "/bookings", winner))).GetProperty("code").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await guest.PostAsJsonAsync(Root + "/bookings/track", new { code, token = Token() })).StatusCode);

        var hoian = await GetAsync(guest, Root + "/tours/hoian");
        var ninhbinh = await GetAsync(guest, Root + "/tours/ninhbinh");
        var hoiAnDeparture = hoian.GetProperty("departures")[0].GetProperty("id").GetGuid();
        var ninhBinhDeparture = ninhbinh.GetProperty("departures")[0].GetProperty("id").GetGuid();
        var available = await GetAsync(guest, Root + $"/departures/{hoiAnDeparture}/availability?guests=1");
        var guide = Assert.Single(available.GetProperty("guides").EnumerateArray()).GetProperty("id").GetGuid();
        var wrongHours = await admin.PostAsJsonAsync(Root + "/admin/departures", new
        {
            tourId = hoian.GetProperty("id").GetGuid(), startsAt = DateTimeOffset.UtcNow.AddDays(45).Date.AddHours(9).ToString("yyyy-MM-dd'T'HH:mm:ss") + "+07:00",
            endsAt = DateTimeOffset.UtcNow.AddDays(45).Date.AddHours(12).ToString("yyyy-MM-dd'T'HH:mm:ss") + "+07:00", capacity = 5, isOpen = true,
        });
        Assert.Equal(HttpStatusCode.BadRequest, wrongHours.StatusCode);
        var privateRequests = new[] { Hold(hoiAnDeparture, guide, 1, hoian.GetProperty("price").GetInt64()),
            Hold(ninhBinhDeparture, guide, 1, ninhbinh.GetProperty("price").GetInt64()) };
        var privateBids = await Task.WhenAll(privateRequests.Select(request => guest.PostAsJsonAsync(Root + "/bookings", request)));
        Assert.Single(privateBids, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Single(privateBids, response => response.StatusCode == HttpStatusCode.Conflict);
        var from = Uri.EscapeDataString(DateTimeOffset.UtcNow.ToString("O"));
        var to = Uri.EscapeDataString(DateTimeOffset.UtcNow.AddDays(30).ToString("O"));
        var schedule = await GetAsync(admin, Root + $"/admin/guides/{guide}/schedule?from={from}&to={to}");
        Assert.Contains(schedule.EnumerateArray(), item => item.GetProperty("kind").GetString() == TravelStates.Held);

        var ticketToken = Token();
        var ticket = await ValueAsync(await guest.PostAsJsonAsync(Root + "/support", new
        {
            name = "Test Guest", email = "visitor@example.test", message = "Điểm đón ở đâu?", token = ticketToken,
            booking = new { code, token = winner.Token },
        }));
        var queue = await GetAsync(admin, Root + "/admin/tickets");
        var ticketCode = ticket.GetProperty("code").GetString();
        var ticketId = queue.EnumerateArray().Single(row => row.GetProperty("code").GetString() == ticketCode).GetProperty("id").GetGuid();
        (await admin.PutAsJsonAsync(Root + $"/admin/tickets/{ticketId}", new { status = "Closed", reply = "Tại bến tàu." })).EnsureSuccessStatusCode();
        var trackedTicket = await ValueAsync(await guest.PostAsJsonAsync(Root + "/support/track", new { code = ticketCode, token = ticketToken }));
        Assert.Equal("Tại bến tàu.", trackedTicket.GetProperty("reply").GetString());

        var payos = await ValueAsync(await guest.PostAsJsonAsync(Root + "/payments", new { access = new { code, token = winner.Token }, provider = "payos" }));
        Assert.Equal("https://pay.payos.vn/web/123abc", payos.GetProperty("checkoutUrl").GetString());
        var orderNumber = await fixture.WithTenantDatabaseAsync(tenant, "travel", async db =>
        {
            var booking = await db.TravelBookings.SingleAsync(item => item.Code == code);
            return await db.TravelPayments.Where(row => row.BookingId == booking.Id).Select(row => row.OrderNumber).SingleAsync();
        });

        var fields = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["amount"] = amount / 2, ["code"] = "00", ["currency"] = "VND", ["orderCode"] = orderNumber,
            ["paymentLinkId"] = "123abc", ["reference"] = "SIGNED-TEST-1",
        };
        var normalized = string.Join("&", fields.Select(field => $"{field.Key}={field.Value}"));
        var signature = FakeTravelPaymentHandler.Sign(PostgresApiFixture.TravelTestChecksum, normalized);
        var callback = Root + "/payments/webhooks/payos";
        Assert.Equal(HttpStatusCode.Forbidden, (await guest.PostAsJsonAsync(callback, new { data = fields, signature = new string('0', 64) })).StatusCode);
        (await guest.PostAsJsonAsync(callback, new { data = fields, signature })).EnsureSuccessStatusCode();
        (await guest.PostAsJsonAsync(callback, new { data = fields, signature })).EnsureSuccessStatusCode();
        var partiallyPaid = await ValueAsync(await guest.PostAsJsonAsync(Root + "/bookings/track", new { code, token = winner.Token }));
        Assert.Equal(TravelStates.Held, partiallyPaid.GetProperty("booking").GetProperty("status").GetString());
        Assert.Equal(TravelStates.NeedsReview, partiallyPaid.GetProperty("payment").GetProperty("status").GetString());
        fields["reference"] = "SIGNED-TEST-BALANCE";
        fields["amount"] = amount - amount / 2;
        var balanceSignature = FakeTravelPaymentHandler.Sign(PostgresApiFixture.TravelTestChecksum,
            string.Join("&", fields.Select(field => $"{field.Key}={field.Value}")));
        (await guest.PostAsJsonAsync(callback, new { data = fields, signature = balanceSignature })).EnsureSuccessStatusCode();
        var tracked = await ValueAsync(await guest.PostAsJsonAsync(Root + "/bookings/track", new { code, token = winner.Token }));
        Assert.Equal(TravelStates.Confirmed, tracked.GetProperty("booking").GetProperty("status").GetString());
        var group = Assert.Single((await GetAsync(admin, Root + manifestPath)).GetProperty("groups").EnumerateArray());
        Assert.Equal(code, group.GetProperty("code").GetString());
        Assert.False(group.TryGetProperty("email", out _));
        Assert.False(group.TryGetProperty("accessHash", out _));
        Assert.Equal(TravelStates.Paid, tracked.GetProperty("payment").GetProperty("status").GetString());
        Assert.Equal(2, await fixture.WithTenantDatabaseAsync(tenant, "travel", db => db.TravelPaymentReceipts.CountAsync()));

        var paidBooking = await fixture.WithTenantDatabaseAsync(tenant, "travel",
            db => db.TravelPayments.SingleAsync(row => row.OrderNumber == orderNumber));
        var cancelPath = Root + $"/admin/bookings/{paidBooking.BookingId}/cancel";
        var cancellation = new { fee = 1000, reason = "Yêu cầu từ hành khách" };
        var cancelled = await ValueAsync(await admin.PutAsJsonAsync(cancelPath, cancellation));
        Assert.Equal(amount - 1000, cancelled.GetProperty("refundDue").GetInt64());
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync(cancelPath, cancellation)).StatusCode);
        Assert.Empty((await GetAsync(admin, Root + manifestPath)).GetProperty("groups").EnumerateArray());
        (await admin.PutAsJsonAsync(Root + $"/admin/payments/{paidBooking.Id}", new { note = "REF-TEST", isRefunded = true, expectedReceivedAmount = amount })).EnsureSuccessStatusCode();
        (await guest.PostAsJsonAsync(callback, new { data = fields, signature = balanceSignature })).EnsureSuccessStatusCode();
        var afterRefund = await ValueAsync(await guest.PostAsJsonAsync(Root + "/bookings/track", new { code, token = winner.Token }));
        Assert.Equal(TravelStates.Refunded, afterRefund.GetProperty("payment").GetProperty("status").GetString());
        Assert.Equal(TravelStates.Cancelled, afterRefund.GetProperty("booking").GetProperty("status").GetString());

        fields["reference"] = "SIGNED-LATE";
        fields["amount"] = 1500;
        var lateSignature = FakeTravelPaymentHandler.Sign(PostgresApiFixture.TravelTestChecksum,
            string.Join("&", fields.Select(field => $"{field.Key}={field.Value}")));
        (await guest.PostAsJsonAsync(callback, new { data = fields, signature = lateSignature })).EnsureSuccessStatusCode();
        var review = (await GetAsync(admin, Root + "/admin/payments")).EnumerateArray().Single(p => p.GetProperty("id").GetGuid() == paidBooking.Id);
        Assert.Equal(TravelStates.NeedsReview, review.GetProperty("status").GetString());
        Assert.Equal(amount - 1000, review.GetProperty("refundedAmount").GetInt64());
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync(Root + $"/admin/payments/{paidBooking.Id}",
            new { note = "REF-TEST", isRefunded = true, expectedReceivedAmount = amount })).StatusCode);

        var privateIndex = privateBids[0].IsSuccessStatusCode ? 0 : 1;
        var privateCode = (await ValueAsync(privateBids[privateIndex])).GetProperty("code").GetString()!;
        var privateAccess = new { code = privateCode, token = privateRequests[privateIndex].Token };
        var momo = await ValueAsync(await guest.PostAsJsonAsync(Root + "/payments", new { access = privateAccess, provider = "momo" }));
        Assert.StartsWith("https://test-payment.momo.vn/", momo.GetProperty("checkoutUrl").GetString());
        var expired = await fixture.WithTenantDatabaseAsync(tenant, "travel", async db =>
        {
            var booking = await db.TravelBookings.SingleAsync(row => row.Code == privateCode);
            booking.ExpiresAtUtc = DateTime.UtcNow.AddSeconds(-1);
            await db.SaveChangesAsync();
            return await db.TravelPayments.SingleAsync(row => row.BookingId == booking.Id);
        });
        var momoOrder = "kt-" + expired.OrderNumber;
        var momoFields = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["amount"] = expired.ExpectedAmount, ["extraData"] = "", ["message"] = "Success", ["orderId"] = momoOrder, ["orderInfo"] = "Tour",
            ["orderType"] = "momo_wallet", ["partnerCode"] = "synthetic-momo-partner", ["payType"] = "webApp",
            ["requestId"] = momoOrder, ["responseTime"] = 100, ["resultCode"] = 0, ["transId"] = 98701,
        };
        var momoSigned = "accessKey=synthetic-momo-access&" + string.Join("&", momoFields.Select(field => $"{field.Key}={field.Value}"));
        momoFields["signature"] = FakeTravelPaymentHandler.Sign(PostgresApiFixture.TravelMomoTestSecret, momoSigned);
        Assert.Equal(HttpStatusCode.NoContent, (await guest.PostAsJsonAsync(Root + "/payments/webhooks/momo", momoFields)).StatusCode);
        var expiredView = await ValueAsync(await guest.PostAsJsonAsync(Root + "/bookings/track", privateAccess));
        Assert.Equal(TravelStates.Expired, expiredView.GetProperty("booking").GetProperty("status").GetString());
        Assert.Equal(TravelStates.NeedsReview, expiredView.GetProperty("payment").GetProperty("status").GetString());

        await fixture.WithTenantDatabaseAsync(tenant, "travel", async db =>
        {
            var tour = await db.TravelTours.SingleAsync(row => row.Slug == "kyoto");
            tour.Price = 51_000_000;
            return await db.SaveChangesAsync();
        });
        var kyoto = await GetAsync(guest, Root + "/tours/kyoto");
        var kyotoDeparture = kyoto.GetProperty("departures")[0].GetProperty("id").GetGuid();
        var kyotoOptions = await GetAsync(guest, Root + $"/departures/{kyotoDeparture}/availability");
        var kyotoGuide = Assert.Single(kyotoOptions.GetProperty("guides").EnumerateArray()).GetProperty("id").GetGuid();
        var expensive = Hold(kyotoDeparture, kyotoGuide, 1, 51_000_000);
        var expensiveResult = await ValueAsync(await guest.PostAsJsonAsync(Root + "/bookings", expensive));
        var expensiveAccess = new { code = expensiveResult.GetProperty("code").GetString(), token = expensive.Token };
        var paymentOptions = await ValueAsync(await guest.PostAsJsonAsync(Root + "/bookings/track", expensiveAccess));
        Assert.Equal("payos", Assert.Single(paymentOptions.GetProperty("providers").EnumerateArray()).GetString());
        Assert.Equal(HttpStatusCode.BadRequest,
            (await guest.PostAsJsonAsync(Root + "/payments", new { access = expensiveAccess, provider = "momo" })).StatusCode);
    }

    private static async Task<Guid> CreateTenantAsync(HttpClient client, string key, string adminEmail)
    {
        using var message = await client.PostAsJsonAsync("/api/v1/platform/tenants",
            new { key, name = key == "krung-travel" ? "Krung Travel" : "Empty Travel tenant", applications = new[] { "travel" }, adminEmail });
        return (await ValueAsync(message)).GetProperty("tenant").GetProperty("id").GetGuid();
    }

    private static string Token() => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
    private static HoldRequest Hold(Guid departureId, Guid? guideId, int guests, long amount) =>
        new(departureId, guideId, guests, amount, "Traveler", "traveler@example.test", "0901234500", Token(), true);

    private static async Task<JsonElement> GetAsync(HttpClient client, string url)
    {
        using var response = await client.GetAsync(url);
        return await ValueAsync(response);
    }

    private static async Task<JsonElement> ValueAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, ((int)response.StatusCode).ToString() + " " + body);
        using var json = JsonDocument.Parse(body);
        return json.RootElement.GetProperty("value").Clone();
    }

    private sealed record HoldRequest(Guid DepartureId, Guid? GuideId, int Guests, long QuotedAmount,
        string Name, string Email, string Phone, string Token, bool AcceptedPolicy);
}
