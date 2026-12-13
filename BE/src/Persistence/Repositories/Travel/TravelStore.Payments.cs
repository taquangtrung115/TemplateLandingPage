namespace OnePortal.Persistence.Repositories.Travel;

using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Travel.Operations;
using OnePortal.Contract.Services.V1.Travel.Payments;
using OnePortal.Domain.Entities.Travel;

public sealed partial class TravelStore
{
    public async Task<Result<object>> StartPaymentAsync(TravelPaymentInput input, CancellationToken ct)
    {
        if (input.Access is null || !ValidAccess(input.Access.Code, input.Access.Token)) return Missing();
        var tenantKey = scope.TenantKey ?? "";
        if (input.Provider is not ("momo" or "payos") || !gateway.IsEnabled(tenantKey, input.Provider))
            return Fail("Unavailable", "Phương thức thanh toán chưa được cấu hình.");
        var reservation = await WriteAsync(async () =>
        {
            var booking = await BookingByAccess(input.Access).AsNoTracking().SingleOrDefaultAsync(ct);
            if (booking is null) return Missing();
            if (BookingStatus(booking, Now) != TravelStates.Held) return Conflict("Đơn không còn giữ chỗ.");
            if (!gateway.SupportsAmount(input.Provider, booking.Amount))
                return Invalid("Số tiền vượt hạn mức của phương thức này. Vui lòng chọn cách thanh toán khác.");
            var payment = await database.TravelPayments.SingleOrDefaultAsync(row => row.BookingId == booking.Id, ct);
            if (payment is not null && (payment.Status != TravelStates.Pending ||
                (payment.Provider != input.Provider && IsPaymentLocked(payment))))
                return Conflict("Đơn đã có giao dịch thanh toán khác.");
            if (payment is null || payment.Provider != input.Provider)
            {
                var order = await database.Database.SqlQueryRaw<long>("SELECT nextval('travel.\"PaymentOrderNumbers\"') AS \"Value\"").SingleAsync(ct);
                if (payment is null)
                {
                    payment = new TravelPayment { BookingId = booking.Id, ExpectedAmount = booking.Amount };
                    database.TravelPayments.Add(payment);
                }
                payment.Provider = input.Provider;
                payment.OrderNumber = order;
            }
            return Ok(new PaymentStart(payment.Id, payment.CheckoutUrl,
                new TravelPaymentRequest(payment.OrderNumber, booking.Amount, booking.Code, booking.ExpiresAtUtc)));
        }, ct);
        if (reservation.IsFailure) return reservation;
        var start = (PaymentStart)reservation.Value;
        if (start.CheckoutUrl is not null) return Ok(new { start.CheckoutUrl });
        var link = await gateway.CreateAsync(tenantKey, input.Provider, start.Request, ct);
        if (link is null) return Fail("Unavailable", "Chưa tạo được liên kết thanh toán. Vui lòng thử lại hoặc liên hệ hỗ trợ.");
        return await WriteAsync(async () =>
        {
            var payment = await database.TravelPayments.FindAsync([start.Id], ct);
            if (payment is null) return Missing();
            // A competing request may switch providers before the first checkout URL is published.
            if (payment.Provider != input.Provider || payment.OrderNumber != start.Request.OrderNumber)
                return Conflict("Phương thức thanh toán vừa thay đổi. Vui lòng tra cứu lại.");
            if (payment.LinkId is not null && link.LinkId is not null && payment.LinkId != link.LinkId)
                return Conflict("Mã thanh toán vừa thay đổi.");
            var booking = await database.TravelBookings.AsNoTracking().SingleAsync(row => row.Id == payment.BookingId, ct);
            if (BookingStatus(booking, Now) != TravelStates.Held || payment.Status != TravelStates.Pending)
                return Conflict("Đơn đã thay đổi trạng thái. Vui lòng tra cứu lại.");
            payment.CheckoutUrl = link.CheckoutUrl;
            payment.LinkId ??= link.LinkId;
            return Ok(new { payment.CheckoutUrl });
        }, ct);
    }

    public Task<Result<object>> ReceivePaymentAsync(string provider, JsonElement payload, CancellationToken ct)
    {
        var notice = gateway.Verify(scope.TenantKey ?? "", provider, payload);
        if (notice is null) return Task.FromResult(Fail("Forbidden", "Xác thực thông báo thanh toán thất bại."));
        if (notice.OrderNumber == 0) return Task.FromResult(Ok(new { accepted = true }));
        return WriteAsync(async () =>
        {
            var payment = await database.TravelPayments.SingleOrDefaultAsync(row => row.OrderNumber == notice.OrderNumber && row.Provider == provider, ct);
            if (payment is null) return Missing();
            if (payment.LinkId is not null && payment.LinkId != notice.LinkId)
                return Conflict("Mã liên kết thanh toán không khớp.");
            if (notice.Reference.Length == 0) return Ok(new { accepted = true });
            var existing = await database.TravelPaymentReceipts.AsNoTracking()
                .SingleOrDefaultAsync(row => row.Reference == notice.Reference && row.Provider == provider, ct);
            if (existing is not null)
                return existing.PaymentId == payment.Id && existing.Amount == notice.Amount
                    ? Ok(new { accepted = true }) : Conflict("Mã giao dịch đã được ghi nhận.");

            var booking = await database.TravelBookings.SingleAsync(row => row.Id == payment.BookingId, ct);
            var now = Now;
            database.TravelPaymentReceipts.Add(new TravelPaymentReceipt
            {
                PaymentId = payment.Id, Provider = provider, Reference = notice.Reference, Amount = notice.Amount, ReceivedAtUtc = now,
            });
            payment.LinkId ??= notice.LinkId;
            payment.Reference ??= notice.Reference;
            payment.ReceivedAtUtc = now;
            // Rows refunded before amount tracking was introduced were settled in full.
            if (payment.Status == TravelStates.Refunded && payment.RefundedAmount == 0)
                payment.RefundedAmount = payment.ReceivedAmount ?? 0;
            payment.ReceivedAmount = (payment.ReceivedAmount ?? 0) + notice.Amount;
            var canConfirm = payment.Status == TravelStates.Pending ||
                (provider == "payos" && payment.Status == TravelStates.NeedsReview && payment.ReviewNote is null);
            if (BookingStatus(booking, now) == TravelStates.Held && canConfirm &&
                payment.ReceivedAmount == payment.ExpectedAmount && (provider != "momo" || notice.Amount == payment.ExpectedAmount))
            {
                payment.Status = TravelStates.Paid;
                booking.Status = TravelStates.Confirmed;
            }
            else
                // A new receipt after cancellation or refund requires a fresh reconciliation.
                payment.Status = TravelStates.NeedsReview;
            return Ok(new { accepted = true });
        }, ct);
    }

    public Task<Result<object>> CancelConfirmedBookingAsync(Guid id, CancelConfirmedBookingInput input, CancellationToken ct) =>
        WriteAsync(async () =>
        {
            if (actor?.Role != "Admin" || actor.UserId is not Guid userId) return Fail("Forbidden", "Cần quyền điều hành.");
            if (!Required(input.Reason, 500) || input.Fee < 0) return Invalid("Kiểm tra lý do và phí hủy.");
            var booking = await database.TravelBookings.SingleOrDefaultAsync(item => item.Id == id, ct);
            if (booking is null) return Missing();
            if (booking.Status != TravelStates.Confirmed || input.Fee > booking.Amount)
                return Conflict("Kiểm tra trạng thái booking và mức phí hủy.");
            if (!await database.TravelDepartures.AnyAsync(d => d.Id == booking.DepartureId && d.StartsAtUtc > Now, ct))
                return Conflict("Không hủy chuyến đã khởi hành.");
            var payment = await database.TravelPayments.SingleOrDefaultAsync(row => row.BookingId == id, ct);
            if (payment is null || payment.Status != TravelStates.Paid || payment.ReceivedAmount != booking.Amount)
                return Conflict("Cần đối soát tiền đã nhận trước khi hủy.");
            booking.Status = TravelStates.Cancelled;
            booking.CancellationFee = input.Fee;
            booking.CancelledBy = userId;
            booking.CancelledAtUtc = Now;
            booking.CancellationReason = input.Reason.Trim();
            if (input.Fee < booking.Amount) payment.Status = TravelStates.NeedsReview;
            return Ok(new { booking.Code, booking.Status, RefundDue = booking.Amount - input.Fee });
        }, ct);

    public Task<Result<object>> ReviewPaymentAsync(Guid id, TravelPaymentReview input, CancellationToken ct) => WriteAsync(async () =>
    {
        if (!Required(input.Note, 1500)) return Invalid();
        var row = await database.TravelPayments.FindAsync([id], ct);
        if (row is null) return Missing();
        var booking = await database.TravelBookings.SingleAsync(item => item.Id == row.BookingId, ct);
        if (row.Status != TravelStates.NeedsReview &&
            !(row.Status == TravelStates.Pending && row.ReceivedAmount > 0 && BookingStatus(booking, Now) == TravelStates.Expired))
            return Conflict("Giao dịch chưa cần đối soát.");
        if (input.IsRefunded && booking.Status == TravelStates.Confirmed)
            return Conflict("Booking đã xác nhận. Ghi chú khoản hoàn chênh lệch trong đối soát.");
        if (input.IsRefunded)
        {
            if (input.ExpectedReceivedAmount != row.ReceivedAmount || row.ReceivedAmount is not long received ||
                received - booking.CancellationFee <= row.RefundedAmount)
                return Conflict("Số tiền đã thay đổi. Hãy tải lại giao dịch trước khi ghi nhận hoàn tiền.");
            row.RefundedAmount = received - booking.CancellationFee;
        }
        row.ReviewNote = input.Note.Trim();
        row.Status = input.IsRefunded ? TravelStates.Refunded : TravelStates.NeedsReview;
        return Ok(new { row.Id, row.Status });
    }, ct);

    private static bool IsPaymentLocked(TravelPayment payment) => payment.CheckoutUrl is not null || payment.LinkId is not null
        || payment.ReceivedAmount.HasValue || payment.Status != TravelStates.Pending;

    private sealed record PaymentStart(Guid Id, string? CheckoutUrl, TravelPaymentRequest Request);
}
