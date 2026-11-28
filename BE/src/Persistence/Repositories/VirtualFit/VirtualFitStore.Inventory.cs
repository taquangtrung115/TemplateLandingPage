namespace OnePortal.Persistence.Repositories.VirtualFit;

using Microsoft.EntityFrameworkCore;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit;
using OnePortal.Contract.Services.V1.VirtualFit.Inventory;
using OnePortal.Domain.Entities.VirtualFit;

public sealed partial class VirtualFitStore
{
    #region Inventory queries
    public async Task<Result<VfitPage<VfitInventorySkuView>>> GetInventoryAsync(VfitInventoryFilter filter, CancellationToken cancellationToken)
    {
        if (!IsAdmin) return Forbidden<VfitPage<VfitInventorySkuView>>();
        var search = Clean(filter.Search);
        if (!Fits(search, 120)) return Invalid<VfitPage<VfitInventorySkuView>>("Từ khóa quá dài.");
        var pattern = Pattern(search ?? "");
        var query = from sku in database.VfitProductVariantSkus.AsNoTracking()
                    join product in database.VfitProducts.AsNoTracking() on sku.ProductId equals product.Id
                    join category in database.VfitCategories.AsNoTracking() on product.CategoryId equals category.Id
                    where (filter.ProductId == null || sku.ProductId == filter.ProductId)
                       && (filter.CategorySlug == null || category.Slug == filter.CategorySlug)
                       && (!filter.LowStockOnly || sku.IsActive && product.IsActive && category.IsActive && sku.StockQty - sku.ReservedQty <= sku.ReorderPoint)
                       && (search == null || EF.Functions.ILike(sku.SkuCode, pattern, "\\") || EF.Functions.ILike(product.Name, pattern, "\\"))
                    orderby sku.SkuCode, sku.Id
                    select new VfitInventorySkuView(sku.Id, sku.ProductId, sku.SkuCode, product.Name, sku.Size, sku.ColorName, sku.ColorHex,
                        sku.StockQty, sku.ReservedQty, sku.StockQty - sku.ReservedQty, sku.ReorderPoint, sku.AverageCost, sku.IsActive, sku.Revision);
        return Page(await PageAsync(query, filter.Page, filter.PageSize, cancellationToken), row => row);
    }

    public async Task<Result<VfitPage<VfitLedgerView>>> GetLedgerAsync(VfitLedgerFilter filter, CancellationToken cancellationToken)
    {
        if (!IsAdmin) return Forbidden<VfitPage<VfitLedgerView>>();
        if (filter.To < filter.From || filter.To == DateOnly.MaxValue || filter.From is { Year: < 1900 })
            return Invalid<VfitPage<VfitLedgerView>>("Khoảng ngày chưa hợp lệ.");
        var query = database.VfitInventoryLedger.AsNoTracking();
        if (Clean(filter.SkuCode) is { } skuCode) query = query.Where(row => row.SkuCode == skuCode);
        if (filter.From is { } from) query = query.Where(row => row.CreatedAtUtc >= TimeZoneInfo.ConvertTimeToUtc(from.ToDateTime(TimeOnly.MinValue), StoreTimeZone));
        if (filter.To is { } to) query = query.Where(row => row.CreatedAtUtc < TimeZoneInfo.ConvertTimeToUtc(to.AddDays(1).ToDateTime(TimeOnly.MinValue), StoreTimeZone));
        var page = await PageAsync(query.OrderByDescending(row => row.CreatedAtUtc).ThenByDescending(row => row.Id), filter.Page, filter.PageSize, cancellationToken);
        return Page(page, row => new VfitLedgerView(row.Id, row.VariantSkuId, row.SkuCode, row.MovementType, row.BeforeStockQty, row.DeltaQty,
            row.AfterStockQty, row.BeforeReservedQty, row.AfterReservedQty, row.ReferenceType, row.ReferenceCode, row.Note, row.CreatedAtUtc, row.CreatedByUserId));
    }

    public async Task<Result<VfitPage<VfitReceiptView>>> GetReceiptsAsync(VfitQueueFilter filter, CancellationToken cancellationToken)
    {
        if (!IsAdmin) return Forbidden<VfitPage<VfitReceiptView>>();
        var search = Clean(filter.Search);
        if (!Fits(search, 120)) return Invalid<VfitPage<VfitReceiptView>>("Từ khóa quá dài.");
        var pattern = Pattern(search ?? "");
        var query = database.VfitStockReceipts.AsNoTracking()
            .Where(row => (filter.Status == null || row.Status == filter.Status)
                && (search == null || EF.Functions.ILike(row.ReceiptCode, pattern, "\\") || EF.Functions.ILike(row.SupplierName, pattern, "\\")));
        var page = await PageAsync(query.OrderByDescending(row => row.CreatedAtUtc).ThenByDescending(row => row.Id).Include(row => row.Items).AsSplitQuery(),
            filter.Page, filter.PageSize, cancellationToken);
        return Page(page, ReceiptView);
    }
    #endregion

    #region Inventory commands
    public Task<Result<VfitInventorySkuView>> AdjustInventoryAsync(VfitAdjustmentInput input, CancellationToken cancellationToken) =>
        WriteAsync<VfitInventorySkuView>(async () =>
        {
            if (input.DeltaQty == 0 || input.DeltaQty is < -MaxStock or > MaxStock || !Required(input.Note, 500))
                return Invalid<VfitInventorySkuView>("Nhập số lượng chênh lệch và lý do kiểm kê.");
            var sku = await database.VfitProductVariantSkus.SingleOrDefaultAsync(row => row.Id == input.VariantSkuId, cancellationToken);
            if (sku is null) return Missing<VfitInventorySkuView>();
            if (sku.Revision != input.ExpectedRevision) return Conflict<VfitInventorySkuView>();
            if (sku.StockQty + input.DeltaQty < sku.ReservedQty || sku.StockQty + input.DeltaQty > MaxStock)
                return Conflict<VfitInventorySkuView>("Tồn thực tế phải bao gồm số lượng đang giữ và nằm trong giới hạn kho.");
            var name = await database.VfitProducts.AsNoTracking().Where(row => row.Id == sku.ProductId)
                .Select(row => row.Name).SingleAsync(cancellationToken);
            var now = DateTime.UtcNow;
            Move(sku, input.DeltaQty, 0, "Adjustment", "Manual", Code("ADJ", now), input.Note, now, actor.UserId);
            return InventoryView(sku, name);
        }, cancellationToken);

    public Task<Result<VfitReceiptView>> CreateReceiptAsync(VfitReceiptInput input, CancellationToken cancellationToken) =>
        WriteAsync<VfitReceiptView>(async () =>
        {
            if (!Required(input.SupplierName, 140) || !Fits(input.SupplierPhone, 28) || !Fits(input.WarehouseLocation, 250) || !Fits(input.Note, 1000)
                || input.Items is null || input.Items.Count is < 1 or > MaxLines
                || input.Items.Any(row => row is null || row.Quantity is < 1 or > MaxStock || !Cost(row.UnitCost))
                || input.Items.Select(row => row.VariantSkuId).Distinct().Count() != input.Items.Count)
                return Invalid<VfitReceiptView>("Kiểm tra nhà cung cấp, các SKU khác nhau, số lượng và giá nhập.");
            var ids = input.Items.Select(row => row.VariantSkuId).ToArray();
            var skus = await (from sku in database.VfitProductVariantSkus.AsNoTracking()
                              join product in database.VfitProducts.AsNoTracking() on sku.ProductId equals product.Id
                              where Enumerable.Contains(ids, sku.Id) && sku.IsActive
                              select new { Sku = sku, ProductName = product.Name })
                .ToDictionaryAsync(row => row.Sku.Id, cancellationToken);
            if (skus.Count != ids.Length) return Invalid<VfitReceiptView>("Có SKU nhập hàng không khả dụng.");
            var now = DateTime.UtcNow;
            var receipt = Own(new VfitStockReceipt { ReceiptCode = Code("PN", now), SupplierName = input.SupplierName.Trim(),
                SupplierPhone = Clean(input.SupplierPhone), WarehouseLocation = Clean(input.WarehouseLocation), Note = Clean(input.Note),
                CreatedAtUtc = now, CreatedByUserId = actor.UserId });
            foreach (var line in input.Items)
            {
                var entry = skus[line.VariantSkuId];
                receipt.Items.Add(Own(new VfitStockReceiptItem { ReceiptId = receipt.Id, VariantSkuId = entry.Sku.Id, ProductId = entry.Sku.ProductId,
                    SkuCode = entry.Sku.SkuCode, ProductName = entry.ProductName, Size = entry.Sku.Size, ColorName = entry.Sku.ColorName,
                    Quantity = line.Quantity, UnitCost = line.UnitCost, LineTotal = line.Quantity * line.UnitCost }));
            }
            receipt.TotalQuantity = receipt.Items.Sum(row => row.Quantity);
            receipt.TotalCost = receipt.Items.Sum(row => row.LineTotal);
            if (receipt.TotalCost >= 10_000_000_000_000_000m)
                return Invalid<VfitReceiptView>("Tổng giá trị phiếu vượt giới hạn.");
            database.VfitStockReceipts.Add(receipt);
            return ReceiptView(receipt);
        }, cancellationToken);

    public Task<Result<VfitReceiptView>> SetReceiptStatusAsync(Guid id, VfitReceiptStatusInput input, bool complete, CancellationToken cancellationToken) =>
        WriteAsync<VfitReceiptView>(async () =>
        {
            var receipt = await database.VfitStockReceipts.Include(row => row.Items).SingleOrDefaultAsync(row => row.Id == id, cancellationToken);
            if (receipt is null) return Missing<VfitReceiptView>();
            if (receipt.Revision != input.ExpectedRevision || receipt.Status != "Draft")
                return Conflict<VfitReceiptView>("Chỉ cập nhật được phiếu nhập còn ở trạng thái nháp.");
            if (!complete)
            {
                receipt.Status = "Cancelled";
                receipt.Revision++;
                return ReceiptView(receipt);
            }

            var ids = receipt.Items.Select(row => row.VariantSkuId).ToArray();
            var skus = await database.VfitProductVariantSkus.Where(row => Enumerable.Contains(ids, row.Id)).ToDictionaryAsync(row => row.Id, cancellationToken);
            if (receipt.Items.Any(line => !skus.TryGetValue(line.VariantSkuId, out var sku) || !sku.IsActive || sku.StockQty + line.Quantity > MaxStock))
                return Conflict<VfitReceiptView>("SKU đã ngừng hoạt động hoặc số lượng vượt giới hạn kho.");
            var now = DateTime.UtcNow;
            foreach (var line in receipt.Items)
            {
                var sku = skus[line.VariantSkuId];
                sku.AverageCost = decimal.Round((sku.StockQty * sku.AverageCost + line.LineTotal) / (sku.StockQty + line.Quantity), 2, MidpointRounding.AwayFromZero);
                Move(sku, line.Quantity, 0, "Import", "Receipt", receipt.ReceiptCode, receipt.Note, now, actor.UserId);
            }
            receipt.Status = "Completed";
            receipt.CompletedAtUtc = now;
            receipt.Revision++;
            return ReceiptView(receipt);
        }, cancellationToken);
    #endregion

    #region Stock movements and mappings
    private void Move(VfitProductVariantSku sku, int stockDelta, int reservedDelta, string kind, string referenceType, string referenceCode,
        string? note, DateTime utc, Guid? userId, bool incrementRevision = true)
    {
        database.VfitInventoryLedger.Add(Own(ApplyMovement(sku, stockDelta, reservedDelta, kind, referenceType, referenceCode, note, utc, userId, incrementRevision)));
    }

    internal static VfitInventoryLedger ApplyMovement(VfitProductVariantSku sku, int stockDelta, int reservedDelta, string kind,
        string referenceType, string referenceCode, string? note, DateTime utc, Guid? userId = null, bool incrementRevision = true)
    {
        var entry = new VfitInventoryLedger
        {
            VariantSkuId = sku.Id, SkuCode = sku.SkuCode, MovementType = kind, BeforeStockQty = sku.StockQty,
            DeltaQty = stockDelta, AfterStockQty = sku.StockQty + stockDelta, BeforeReservedQty = sku.ReservedQty,
            AfterReservedQty = sku.ReservedQty + reservedDelta, ReferenceType = referenceType, ReferenceCode = referenceCode,
            Note = Clean(note), CreatedByUserId = userId, CreatedAtUtc = utc,
        };
        sku.StockQty = entry.AfterStockQty;
        sku.ReservedQty = entry.AfterReservedQty;
        if (incrementRevision) sku.Revision++;
        return entry;
    }

    private static VfitInventorySkuView InventoryView(VfitProductVariantSku row, string productName) => new(row.Id, row.ProductId, row.SkuCode,
        productName, row.Size, row.ColorName, row.ColorHex, row.StockQty, row.ReservedQty, row.AvailableQty, row.ReorderPoint, row.AverageCost, row.IsActive, row.Revision);

    private static VfitReceiptView ReceiptView(VfitStockReceipt row) => new(row.Id, row.ReceiptCode, row.SupplierName, row.SupplierPhone,
        row.WarehouseLocation, row.Note, row.Status, row.TotalQuantity, row.TotalCost, row.CreatedAtUtc, row.CompletedAtUtc, row.Revision,
        row.Items.OrderBy(line => line.SkuCode).Select(line => new VfitReceiptLineView(line.Id, line.VariantSkuId, line.SkuCode,
            line.ProductName, line.Size, line.ColorName, line.Quantity, line.UnitCost, line.LineTotal)).ToArray());
    #endregion
}
