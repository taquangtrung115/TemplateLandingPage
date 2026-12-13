namespace OnePortal.Persistence.Repositories.VirtualFit;

using Microsoft.EntityFrameworkCore;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit;
using OnePortal.Contract.Services.V1.VirtualFit.Bills;
using OnePortal.Domain.Entities.VirtualFit;

public sealed partial class VirtualFitStore
{
    #region Bill queries
    public async Task<Result<VfitBillView>> TrackBillAsync(string? billNumber, string? orderCode, string phone, CancellationToken cancellationToken)
    {
        var number = Phone(phone);
        var bill = Clean(billNumber)?.ToUpperInvariant();
        var order = Clean(orderCode)?.ToUpperInvariant();
        if (number is null || (bill is null && order is null) || !Fits(bill, 32) || !Fits(order, 32))
            return Invalid<VfitBillView>("Nhập mã hóa đơn hoặc mã đơn và số điện thoại đặt hàng.");
        var query = database.VfitBills.AsNoTracking().Include(row => row.Details).Where(row => row.CustomerPhone == number);
        var result = bill is not null
            ? await query.SingleOrDefaultAsync(row => row.BillNumber == bill && (order == null || row.OrderCode == order), cancellationToken)
            : await query.SingleOrDefaultAsync(row => row.OrderCode == order && row.BillingStatus == "Issued", cancellationToken);
        return result is null ? Missing<VfitBillView>() : await BillWithPaymentsAsync(result, cancellationToken);
    }

    public async Task<Result<VfitBillView>> GetBillAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!IsAdmin) return Forbidden<VfitBillView>();
        var row = await database.VfitBills.AsNoTracking().Include(row => row.Details).SingleOrDefaultAsync(bill => bill.Id == id, cancellationToken);
        return row is null ? Missing<VfitBillView>() : await BillWithPaymentsAsync(row, cancellationToken);
    }

    public async Task<Result<VfitPage<VfitBillView>>> GetBillsAsync(VfitQueueFilter filter, CancellationToken cancellationToken)
    {
        if (!IsAdmin) return Forbidden<VfitPage<VfitBillView>>();
        var search = Clean(filter.Search);
        if (!Fits(search, 120)) return Invalid<VfitPage<VfitBillView>>("Từ khóa quá dài.");
        var pattern = Pattern(search ?? "");
        var query = database.VfitBills.AsNoTracking().Where(row => (filter.Status == null || row.BillingStatus == filter.Status)
            && (search == null || EF.Functions.ILike(row.BillNumber, pattern, "\\") || EF.Functions.ILike(row.OrderCode, pattern, "\\")
                || EF.Functions.ILike(row.CustomerName, pattern, "\\")));
        var page = await PageAsync(query.OrderByDescending(row => row.IssuedAtUtc).ThenByDescending(row => row.Id), filter.Page, filter.PageSize, cancellationToken);
        return Page(page, row => BillView(row, []));
    }
    #endregion

    #region Bill commands
    public Task<Result<VfitBillView>> IssueBillAsync(Guid orderId, CancellationToken cancellationToken) =>
        WriteAsync<VfitBillView>(async () =>
        {
            var order = await database.VfitOrders.AsNoTracking().Include(row => row.Items).SingleOrDefaultAsync(row => row.Id == orderId, cancellationToken);
            if (order is null) return Missing<VfitBillView>();
            if (order.OrderStatus == "Cancelled") return Conflict<VfitBillView>("Không phát hành hóa đơn cho đơn đã hủy.");
            var bill = await FindIssuedBillAsync(orderId, cancellationToken, includeDetails: true);
            var verified = await database.VfitPaymentTransactions.SingleOrDefaultAsync(row => row.OrderId == orderId && row.Status == "Verified", cancellationToken);
            bill = await EnsureBillAsync(order, bill, DateTime.UtcNow, cancellationToken, verified);
            return BillView(bill, verified is null ? [] : [BillPayment(verified)]);
        }, cancellationToken);

    public Task<Result<VfitBillView>> VoidBillAsync(Guid id, VfitVoidBillInput input, CancellationToken cancellationToken) =>
        WriteAsync<VfitBillView>(async () =>
        {
            if (!Required(input.Reason, 500)) return Invalid<VfitBillView>("Nhập lý do hủy hóa đơn.");
            var row = await database.VfitBills.Include(bill => bill.Details).SingleOrDefaultAsync(bill => bill.Id == id, cancellationToken);
            if (row is null) return Missing<VfitBillView>();
            if (row.Revision != input.ExpectedRevision || row.BillingStatus != "Issued") return Conflict<VfitBillView>();
            MarkBillVoided(row, input.Reason.Trim());
            return await BillWithPaymentsAsync(row, cancellationToken);
        }, cancellationToken);
    #endregion

    #region Bill creation and mappings
    private static void MarkBillVoided(VfitBill bill, string reason)
    {
        bill.BillingStatus = "Voided";
        bill.VoidReason = reason;
        bill.Revision++;
    }

    private Task<VfitBill?> FindIssuedBillAsync(Guid orderId, CancellationToken cancellationToken, bool includeDetails = false)
    {
        var query = database.VfitBills.AsQueryable();
        if (includeDetails) query = query.Include(row => row.Details);
        return query.SingleOrDefaultAsync(row => row.OrderId == orderId && row.BillingStatus == "Issued", cancellationToken);
    }

    private async Task<VfitBill> EnsureBillAsync(VfitOrder order, VfitBill? existing, DateTime now, CancellationToken cancellationToken, VfitPaymentTransaction? payment = null)
    {
        var bill = existing;
        if (bill is null)
        {
            bill = CreateBill(order, Code("HD", now), now, actor.UserId);
            Own(bill);
            foreach (var detail in bill.Details) Own(detail);
            database.VfitBills.Add(bill);
            if (payment is null && order.PaymentStatus == "Paid" && order.PaymentMethod != "Cod")
                payment = await database.VfitPaymentTransactions.SingleOrDefaultAsync(row => row.OrderId == order.Id && row.Status == "Verified", cancellationToken);
        }
        else UpdateBillPayment(bill, order);
        if (payment is not null && payment.BillId != bill.Id)
        {
            payment.BillId = bill.Id;
            payment.Revision++;
        }
        return bill;
    }

    internal static VfitBill CreateBill(VfitOrder order, string billNumber, DateTime now, Guid? userId = null)
    {
        var bill = new VfitBill
        {
            OrderId = order.Id, OrderCode = order.OrderCode, BillNumber = billNumber, CustomerName = order.CustomerName,
            CustomerPhone = order.CustomerPhone, ShippingAddress = order.ShippingAddress, SubTotal = order.SubTotal,
            ShippingFee = order.ShippingFee, DiscountAmount = order.DiscountTotal, VatRate = 0, VatAmount = 0,
            GrandTotal = order.GrandTotal, PaymentMethod = order.PaymentMethod, PaymentStatus = order.PaymentStatus,
            PaidAmount = order.PaymentStatus == "Paid" ? order.GrandTotal : 0, IssuedAtUtc = now, IssuedByUserId = userId,
        };
        bill.Details = order.Items.Select(line => new VfitBillDetail
        {
            BillId = bill.Id, OrderItemId = line.Id, ProductId = line.ProductId, VariantSkuId = line.VariantSkuId, SkuCode = line.SkuCode,
            ItemName = line.ProductName, Size = line.Size, ColorName = line.ColorName, Quantity = line.Quantity,
            UnitPrice = line.UnitPrice, LineTotal = line.LineTotal,
        }).ToList();
        return bill;
    }

    private static void UpdateBillPayment(VfitBill bill, VfitOrder order)
    {
        var paidAmount = order.PaymentStatus is "Paid" or "RefundPending" ? order.GrandTotal : 0;
        if (bill.PaymentStatus == order.PaymentStatus && bill.PaidAmount == paidAmount) return;
        bill.PaymentStatus = order.PaymentStatus;
        bill.PaidAmount = paidAmount;
        bill.Revision++;
    }

    private async Task<VfitBillView> BillWithPaymentsAsync(VfitBill row, CancellationToken cancellationToken)
    {
        var payments = await database.VfitPaymentTransactions.AsNoTracking().Where(payment => payment.OrderId == row.OrderId && payment.Status == "Verified")
            .Select(payment => new VfitBillPaymentView(payment.Channel, payment.TransactionCode, payment.ProviderTransId, payment.Amount)).ToArrayAsync(cancellationToken);
        return BillView(row, payments);
    }

    private static VfitBillPaymentView BillPayment(VfitPaymentTransaction row) => new(row.Channel, row.TransactionCode, row.ProviderTransId, row.Amount);

    private static VfitBillView BillView(VfitBill row, IReadOnlyList<VfitBillPaymentView> payments) => new(row.Id, row.BillNumber, row.OrderId,
        row.OrderCode, row.CustomerName, row.CustomerPhone, row.ShippingAddress, row.BillingStatus, row.PaymentMethod, row.PaymentStatus, row.SubTotal,
        row.ShippingFee, row.DiscountAmount, row.VatRate, row.VatAmount, row.GrandTotal, row.PaidAmount, row.IssuedAtUtc, row.VoidReason, row.Revision,
        row.Details.OrderBy(line => line.SkuCode).Select(line => new VfitBillLineView(line.Id, line.SkuCode, line.ItemName, line.Size, line.ColorName,
            line.Quantity, line.UnitPrice, line.DiscountAmount, line.LineTotal, line.TaxAmount)).ToArray(), payments);
    #endregion
}
