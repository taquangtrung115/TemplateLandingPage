namespace OnePortal.Persistence.Repositories.VirtualFit;

using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit;
using OnePortal.Contract.Services.V1.VirtualFit.Orders;
using OnePortal.Domain.Entities.VirtualFit;

public sealed partial class VirtualFitStore
{
    #region Order queries
    public async Task<Result<IReadOnlyList<VfitCartSkuView>>> ValidateCartAsync(IReadOnlyList<VfitOrderLineInput> items, CancellationToken cancellationToken)
    {
        if (items is null || items.Count is < 1 or > MaxLines || items.Any(line => line is null || line.Quantity is < 1 or > 99))
            return Invalid<IReadOnlyList<VfitCartSkuView>>("Giỏ hàng hoặc số lượng chưa hợp lệ.");
        var ids = items.Select(row => row.VariantSkuId).Distinct().ToArray();
        var rows = await (from sku in database.VfitProductVariantSkus.AsNoTracking()
                          join product in database.VfitProducts.AsNoTracking() on sku.ProductId equals product.Id
                          join category in database.VfitCategories.AsNoTracking() on product.CategoryId equals category.Id
                          where Enumerable.Contains(ids, sku.Id) && sku.IsActive && product.IsActive && category.IsActive
                          select new VfitCartSkuView(sku.Id, product.Id, product.Name, product.Slug, sku.SkuCode, sku.Size,
                              sku.ColorName, product.ThumbnailUrl, product.BasePrice, sku.StockQty - sku.ReservedQty)).ToArrayAsync(cancellationToken);
        return Result.Success<IReadOnlyList<VfitCartSkuView>>(rows);
    }

    public async Task<Result<VfitOrderView>> TrackOrderAsync(string orderCode, string phone, CancellationToken cancellationToken)
    {
        var number = Phone(phone);
        var code = Clean(orderCode)?.ToUpperInvariant();
        if (number is null || !Required(code, 32)) return Invalid<VfitOrderView>("Nhập mã đơn và số điện thoại đặt hàng.");
        var order = await OrderDetails(database.VfitOrders.AsNoTracking()).SingleOrDefaultAsync(row => row.OrderCode == code && row.CustomerPhone == number, cancellationToken);
        return order is null ? Missing<VfitOrderView>() : OrderView(order, await IssuedBillNumberAsync(order.Id, cancellationToken), false);
    }

    public async Task<Result<VfitOrderView>> GetOrderAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!IsAdmin) return Forbidden<VfitOrderView>();
        var row = await OrderDetails(database.VfitOrders.AsNoTracking()).SingleOrDefaultAsync(order => order.Id == id, cancellationToken);
        return row is null ? Missing<VfitOrderView>() : OrderView(row, await IssuedBillNumberAsync(id, cancellationToken), true);
    }

    public async Task<Result<VfitPage<VfitOrderView>>> GetOrdersAsync(VfitOrderFilter filter, CancellationToken cancellationToken)
    {
        if (!IsAdmin) return Forbidden<VfitPage<VfitOrderView>>();
        var search = Clean(filter.Search);
        if (!Fits(search, 120)) return Invalid<VfitPage<VfitOrderView>>("Từ khóa quá dài.");
        var pattern = Pattern(search ?? "");
        var query = database.VfitOrders.AsNoTracking().Where(row => (filter.Status == null || row.OrderStatus == filter.Status)
            && (filter.PaymentStatus == null || row.PaymentStatus == filter.PaymentStatus)
            && (search == null || EF.Functions.ILike(row.OrderCode, pattern, "\\") || EF.Functions.ILike(row.CustomerName, pattern, "\\")
                || EF.Functions.ILike(row.CustomerPhone, pattern, "\\")));
        var page = await PageAsync(query.OrderByDescending(row => row.CreatedAtUtc).ThenByDescending(row => row.Id),
            filter.Page, filter.PageSize, cancellationToken);
        var ids = page.Rows.Select(row => row.Id).ToArray();
        var bills = await database.VfitBills.AsNoTracking().Where(row => Enumerable.Contains(ids, row.OrderId) && row.BillingStatus == "Issued")
            .ToDictionaryAsync(row => row.OrderId, row => row.BillNumber, cancellationToken);
        return Page(page, row => OrderView(row, bills.GetValueOrDefault(row.Id), true));
    }

    public async Task<Result<VfitDashboardView>> GetDashboardAsync(CancellationToken cancellationToken)
    {
        if (!IsAdmin) return Forbidden<VfitDashboardView>();
        var localDate = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, StoreTimeZone).Date;
        var today = TimeZoneInfo.ConvertTimeToUtc(localDate, StoreTimeZone);
        var orderStats = await database.VfitOrders.AsNoTracking()
            .Where(row => row.OrderStatus == "Pending" || row.OrderStatus == "Shipping" || row.PaidAtUtc >= today)
            .GroupBy(row => 1).Select(rows => new
            {
                Paid = rows.Sum(row => row.PaymentStatus == "Paid" && row.PaidAtUtc >= today && !row.IsDemo ? row.GrandTotal : 0),
                DemoPaid = rows.Sum(row => row.PaymentStatus == "Paid" && row.PaidAtUtc >= today && row.IsDemo ? row.GrandTotal : 0),
                Pending = rows.Count(row => row.OrderStatus == "Pending"),
                Shipping = rows.Count(row => row.OrderStatus == "Shipping"),
            }).SingleOrDefaultAsync(cancellationToken);
        var low = await (from sku in database.VfitProductVariantSkus.AsNoTracking()
                         join product in database.VfitProducts.AsNoTracking() on sku.ProductId equals product.Id
                         join category in database.VfitCategories.AsNoTracking() on product.CategoryId equals category.Id
                         where sku.IsActive && product.IsActive && category.IsActive && sku.StockQty - sku.ReservedQty <= sku.ReorderPoint
                         select sku.Id).CountAsync(cancellationToken);
        var pending = await database.VfitPaymentTransactions.AsNoTracking().CountAsync(row => row.Status == "PendingVerify", cancellationToken);
        return new VfitDashboardView(orderStats?.Paid ?? 0, orderStats?.DemoPaid ?? 0, orderStats?.Pending ?? 0, orderStats?.Shipping ?? 0, low, pending);
    }
    #endregion

    #region Checkout and order workflow
    public Task<Result<VfitOrderView>> CreateOrderAsync(VfitOrderInput input, CancellationToken cancellationToken) =>
        WriteAsync<VfitOrderView>(async () =>
        {
            var phone = Phone(input.CustomerPhone);
            var email = Clean(input.CustomerEmail);
            var address = Clean(input.ShippingAddress);
            if (input.CheckoutRequestId == Guid.Empty || phone is null || !Required(input.CustomerName, 140)
                || !Fits(email, 254) || (email is not null && (!MailAddress.TryCreate(email, out var parsed) || parsed.Address != email))
                || !Fits(address, 500) || !Fits(input.Notes, 1000) || !CarrierAllowed(input.DeliveryMethod, input.ShippingCarrier)
                || (input.DeliveryMethod != "StorePickup" && address is null) || input.PaymentMethod is not ("MoMo" or "BankVietQr" or "Cod")
                || input.Items is null || input.Items.Count is < 1 or > MaxLines || input.Items.Any(row => row is null || row.Quantity is < 1 or > 99))
                return Invalid<VfitOrderView>("Kiểm tra thông tin nhận hàng và số lượng sản phẩm.");

            var lines = input.Items.GroupBy(row => row.VariantSkuId).Select(group => new VfitOrderLineInput(group.Key, group.Sum(row => row.Quantity)))
                .OrderBy(row => row.VariantSkuId).ToArray();
            if (lines.Any(row => row.Quantity > 99)) return Invalid<VfitOrderView>("Mỗi SKU được đặt tối đa 99 sản phẩm.");
            var fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Serialize(new
            {
                Name = input.CustomerName.Trim(), phone, email, address, input.DeliveryMethod, input.ShippingCarrier, input.PaymentMethod,
                Notes = Clean(input.Notes), lines,
            }))));
            var previous = await OrderDetails(database.VfitOrders.AsNoTracking()).SingleOrDefaultAsync(row => row.CheckoutRequestId == input.CheckoutRequestId, cancellationToken);
            if (previous is not null)
                return previous.CheckoutFingerprint == fingerprint
                    ? OrderView(previous, await IssuedBillNumberAsync(previous.Id, cancellationToken), false)
                    : Conflict<VfitOrderView>("Yêu cầu đặt hàng đã được dùng cho giỏ hàng khác.");

            var config = await ReadPaymentConfigAsync(cancellationToken);
            if (!ChannelEnabled(config, input.PaymentMethod)) return Conflict<VfitOrderView>("Phương thức thanh toán hiện không khả dụng.");
            var ids = lines.Select(row => row.VariantSkuId).ToArray();
            var skus = await (from sku in database.VfitProductVariantSkus
                              join product in database.VfitProducts on sku.ProductId equals product.Id
                              join category in database.VfitCategories on product.CategoryId equals category.Id
                              where Enumerable.Contains(ids, sku.Id) && sku.IsActive && product.IsActive && category.IsActive
                              select new { Sku = sku, ProductName = product.Name, product.BasePrice, product.ThumbnailUrl })
                .AsTracking().ToDictionaryAsync(row => row.Sku.Id, cancellationToken);
            if (skus.Count != ids.Length) return Conflict<VfitOrderView>("Một số sản phẩm trong giỏ đã ngừng bán.");

            var now = DateTime.UtcNow;
            var order = Own(new VfitOrder
            {
                OrderCode = Code("VF", now), CheckoutRequestId = input.CheckoutRequestId, CheckoutFingerprint = fingerprint,
                CustomerName = input.CustomerName.Trim(), CustomerPhone = phone, CustomerEmail = email, ShippingAddress = address,
                DeliveryMethod = input.DeliveryMethod, ShippingCarrier = input.ShippingCarrier ?? DefaultCarrier(input.DeliveryMethod),
                ShippingFee = input.DeliveryMethod == "StandardShipping" ? 25_000 : input.DeliveryMethod == "ExpressSameDay" ? 45_000 : 0,
                PaymentMethod = input.PaymentMethod, Notes = Clean(input.Notes), CreatedAtUtc = now, CreatedByUserId = actor.UserId,
                HoldUntilUtc = input.PaymentMethod == "Cod" ? null : now.AddMinutes(HoldMinutes),
                IsDemo = config.IsDemo && input.PaymentMethod != "Cod",
            });
            foreach (var line in lines)
            {
                var entry = skus[line.VariantSkuId];
                var sku = entry.Sku;
                if (sku.AvailableQty < line.Quantity)
                    return Conflict<VfitOrderView>($"{entry.ProductName} ({sku.ColorName} / {sku.Size}, {sku.SkuCode}) chỉ còn {sku.AvailableQty} sản phẩm.");
                order.Items.Add(Own(new VfitOrderItem { OrderId = order.Id, ProductId = sku.ProductId, VariantSkuId = sku.Id, SkuCode = sku.SkuCode,
                    ProductName = entry.ProductName, Size = sku.Size, ColorName = sku.ColorName, ColorHex = sku.ColorHex,
                    ThumbnailUrl = entry.ThumbnailUrl, UnitPrice = entry.BasePrice, Quantity = line.Quantity,
                    LineTotal = entry.BasePrice * line.Quantity }));
                Move(sku, 0, line.Quantity, "ReserveHold", "Order", order.OrderCode, null, now, actor.UserId);
            }
            order.SubTotal = order.Items.Sum(row => row.LineTotal);
            order.GrandTotal = order.SubTotal + order.ShippingFee;
            if (input.ExpectedGrandTotal is { } expected && order.GrandTotal != expected)
                return Conflict<VfitOrderView>("Giá hoặc phí giao hàng đã thay đổi. Vui lòng kiểm tra lại giỏ hàng.");
            order.ShipmentLogs.Add(Own(Shipment(order, null, order.OrderStatus, null, "Khách hàng", now)));
            database.VfitOrders.Add(order);
            return OrderView(order, null, false);
        }, cancellationToken, requireAdmin: false);

    public Task<Result<VfitOrderView>> SetOrderStatusAsync(Guid id, VfitOrderStatusInput input, CancellationToken cancellationToken) =>
        WriteAsync(() => ChangeStatusAsync(id, input, false, cancellationToken), cancellationToken);

    public Task<Result<VfitOrderView>> ExpireHoldAsync(Guid id, int revision, CancellationToken cancellationToken) =>
        WriteAsync(() => ChangeStatusAsync(id, new VfitOrderStatusInput("Cancelled", null, null,
            "Đã hết thời gian giữ hàng. Nếu đã chuyển tiền, vui lòng liên hệ cửa hàng.", revision), true, cancellationToken),
            cancellationToken, requireAdmin: false);

    private async Task<Result<VfitOrderView>> ChangeStatusAsync(Guid id, VfitOrderStatusInput input, bool automatic, CancellationToken cancellationToken)
    {
        var row = await OrderDetails(database.VfitOrders).SingleOrDefaultAsync(order => order.Id == id, cancellationToken);
        if (row is null) return Missing<VfitOrderView>();
        if (automatic && (row.HoldUntilUtc is null || row.HoldUntilUtc > DateTime.UtcNow || row.PaymentMethod == "Cod"
            || row.PaymentStatus is not ("Unpaid" or "Failed") || row.OrderStatus is not ("Pending" or "Confirmed" or "Packing")))
            return Conflict<VfitOrderView>();
        if (row.Revision != input.ExpectedRevision) return Conflict<VfitOrderView>();
        if (input.Status == "Refunded")
        {
            if (row.OrderStatus != "Cancelled" || row.PaymentStatus != "RefundPending" || !Required(input.Note, 100))
                return Conflict<VfitOrderView>("Cần đơn đã hủy, đang chờ hoàn tiền và mã giao dịch hoàn.");
            row.PaymentStatus = "Refunded";
            row.RefundReference = input.Note!.Trim();
            row.RefundedAtUtc = DateTime.UtcNow;
            row.RefundedBy = actor.UserId;
            row.Revision++;
            foreach (var receipt in await database.VfitBills.Where(b => b.OrderId == row.Id && b.PaymentStatus == "RefundPending").ToListAsync(cancellationToken))
                UpdateBillPayment(receipt, row);
            return OrderView(row, null, true);
        }
        if (input.Status == "Cancelled" && row.PaymentStatus == "PendingVerify")
            return Conflict<VfitOrderView>("Hãy đối soát giao dịch trước khi hủy đơn.");
        if (!CanTransition(row.OrderStatus, input.Status))
            return Conflict<VfitOrderView>("Không thể chuyển sang trạng thái giao hàng này.");
        if (input.Status is "Shipping" or "Delivered" && row.PaymentMethod != "Cod" && row.PaymentStatus != "Paid")
            return Conflict<VfitOrderView>("Cần xác minh đã nhận đủ tiền trước khi giao hàng.");
        var carrier = Clean(input.ShippingCarrier) ?? row.ShippingCarrier;
        var tracking = Clean(input.TrackingNumber) ?? row.TrackingNumber;
        if (!CarrierAllowed(row.DeliveryMethod, carrier) || !Fits(tracking, 80) || !Fits(input.Note, 500)
            || input.Status == "Shipping" && row.DeliveryMethod == "StandardShipping" && tracking is null)
            return Invalid<VfitOrderView>("Kiểm tra đơn vị giao hàng, mã vận đơn và ghi chú.");

        var previous = row.OrderStatus;
        var now = DateTime.UtcNow;
        var bill = await FindIssuedBillAsync(id, cancellationToken);
        if (input.Status is "Shipping" or "Cancelled")
        {
            var ids = row.Items.Select(item => item.VariantSkuId).ToArray();
            var skus = await database.VfitProductVariantSkus.Where(sku => Enumerable.Contains(ids, sku.Id)).ToDictionaryAsync(sku => sku.Id, cancellationToken);
            if (row.Items.Any(line => !skus.TryGetValue(line.VariantSkuId, out var sku) || previous != "Shipping" && sku.ReservedQty < line.Quantity))
                return Conflict<VfitOrderView>("Số lượng giữ kho không khớp với đơn hàng.");
            foreach (var line in row.Items)
            {
                var sku = skus[line.VariantSkuId];
                if (input.Status == "Shipping") Move(sku, -line.Quantity, -line.Quantity, "SaleOut", "Order", row.OrderCode, input.Note, now, actor.UserId);
                else if (previous == "Shipping") Move(sku, line.Quantity, 0, "CustomerReturn", "Order", row.OrderCode, input.Note, now, actor.UserId);
                else Move(sku, 0, -line.Quantity, "ReserveRelease", "Order", row.OrderCode, input.Note, now, actor.UserId);
            }
        }

        row.OrderStatus = input.Status;
        row.ShippingCarrier = carrier;
        row.TrackingNumber = tracking;
        row.AdminNote = Clean(input.Note);
        row.Revision++;
        var shipment = Own(Shipment(row, previous, input.Status, input.Note, automatic ? "Hệ thống" : "Cửa hàng", now));
        row.ShipmentLogs.Add(shipment);
        database.VfitOrderShipmentLogs.Add(shipment);
        if (input.Status == "Delivered")
        {
            row.DeliveredAtUtc = now;
            if (row.PaymentMethod == "Cod" && row.PaymentStatus != "Paid") MarkPaid(row, now);
        }
        if (input.Status == "Cancelled")
        {
            if (!automatic) row.HoldUntilUtc = null;
            if (row.PaymentStatus == "Paid") row.PaymentStatus = "RefundPending";
        }

        if (input.Status is "Confirmed" or "Delivered") bill = await EnsureBillAsync(row, bill, now, cancellationToken);
        else if (input.Status == "Cancelled" && bill is not null)
        {
            UpdateBillPayment(bill, row);
            MarkBillVoided(bill, row.AdminNote ?? "Đơn hàng đã hủy.");
            bill = null;
        }
        else if (bill is not null) UpdateBillPayment(bill, row);
        return OrderView(row, bill?.BillNumber, true);
    }
    #endregion

    #region Order rules and mappings
    internal static bool CanTransition(string current, string? next) => (current, next) switch
    {
        ("Pending", "Confirmed") or ("Confirmed", "Packing") or ("Packing", "Shipping") or ("Shipping", "Delivered") => true,
        ("Pending" or "Confirmed" or "Packing" or "Shipping", "Cancelled") => true,
        _ => false,
    };

    private static string? DefaultCarrier(string method) => method switch { "StandardShipping" => "GHN", "ExpressSameDay" => "Express2H", "StorePickup" => "StorePickup", _ => null };
    private static bool CarrierAllowed(string? method, string? carrier) => method switch
    {
        "StandardShipping" => carrier is null or "GHN" or "GHTK",
        "ExpressSameDay" => carrier is null or "Express2H",
        "StorePickup" => carrier is null or "StorePickup",
        _ => false,
    };

    private static IQueryable<VfitOrder> OrderDetails(IQueryable<VfitOrder> query) =>
        query.Include(row => row.Items).Include(row => row.ShipmentLogs).AsSplitQuery();

    private Task<string?> IssuedBillNumberAsync(Guid orderId, CancellationToken cancellationToken) =>
        database.VfitBills.AsNoTracking().Where(row => row.OrderId == orderId && row.BillingStatus == "Issued")
            .Select(row => (string?)row.BillNumber).SingleOrDefaultAsync(cancellationToken);

    internal static VfitOrderShipmentLog Shipment(VfitOrder order, string? previous, string next, string? note, string actorName, DateTime now) => new()
    {
        OrderId = order.Id, FromStatus = previous, ToStatus = next, Carrier = order.ShippingCarrier, TrackingNumber = order.TrackingNumber,
        LocationOrNote = Clean(note), ActorName = actorName, CreatedAtUtc = now,
    };

    private static void MarkPaid(VfitOrder row, DateTime now)
    {
        row.HoldUntilUtc = null;
        row.PaymentStatus = "Paid";
        row.PaidAtUtc = now;
    }

    private static string? TransferMemo(VfitOrder row) => row.PaymentMethod switch
    {
        "MoMo" => row.OrderCode + " MOMO", "BankVietQr" => row.OrderCode + " BANK", _ => null,
    };

    private static bool CanConfirm(VfitOrder row) => (row.OrderStatus != "Cancelled" || row.HoldUntilUtc.HasValue)
        && row.PaymentMethod != "Cod" && row.PaymentStatus is "Unpaid" or "Failed";

    private static VfitOrderView OrderView(VfitOrder row, string? billNumber, bool admin) => new(row.Id, row.OrderCode, row.CustomerName, row.CustomerPhone,
        row.CustomerEmail, row.ShippingAddress, row.DeliveryMethod, row.ShippingCarrier, row.TrackingNumber, row.ShippingFee,
        row.PaymentMethod, row.PaymentStatus, row.OrderStatus, row.SubTotal, row.DiscountTotal, row.GrandTotal, row.Notes, admin ? row.AdminNote : null,
        row.CreatedAtUtc, row.PaidAtUtc, row.DeliveredAtUtc, row.Revision, billNumber, TransferMemo(row), CanConfirm(row), row.IsDemo,
        row.Items.OrderBy(line => line.SkuCode).Select(line => new VfitOrderLineView(line.Id, line.ProductId, line.VariantSkuId, line.SkuCode,
            line.ProductName, line.Size, line.ColorName, line.ColorHex, line.ThumbnailUrl, line.UnitPrice, line.Quantity, line.LineTotal)).ToArray(),
        row.ShipmentLogs.OrderBy(log => log.CreatedAtUtc).ThenBy(log => log.Id).Select(log => new VfitShipmentView(log.FromStatus, log.ToStatus,
            log.Carrier, log.TrackingNumber, log.LocationOrNote, log.ActorName, log.CreatedAtUtc)).ToArray(),
        row.HoldUntilUtc, admin ? row.RefundReference : null);
    #endregion
}
