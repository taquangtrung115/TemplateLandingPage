namespace OnePortal.VerificationSeed;

using System.Text.Json;
using OnePortal.Domain.Entities.VirtualFit;
using OnePortal.Persistence;

internal static class VirtualFitDemoData
{
    private static readonly string[] Collections = ["Cotton nhẹ", "Cotton dệt dày", "Cotton hữu cơ", "Cotton co giãn"];
    private static readonly string[] Sizes = ["XS", "S", "M", "L", "XL"];

    internal static async Task AddAsync(ApplicationDbContext context, CancellationToken cancellationToken)
    {
        var contents = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "top-basic-tee.png"), cancellationToken);
        var now = DateTime.UtcNow;
        for (var index = 0; index < DemoDataSeed.MinimumRows; index++)
        {
            var number = index + 1;
            var suffix = $"DEMO-{number:00}";
            var title = $"Áo thun {Collections[index / Sizes.Length]} · {Sizes[index % Sizes.Length]}";
            var createdAt = now.AddDays(-index - 3);
            var image = new VfitProductImage { Content = contents, ContentType = "image/png" };
            var imagePath = $"/virtualfit-image/{image.Id:D}";
            var category = new VfitCategory { Name = title, Slug = $"vfit-demo-{number:00}", ImageUrl = "/assets/virtualfit/top-basic-tee.png", SortOrder = 10 + index };
            var product = new VfitProduct { CategoryId = category.Id, Code = $"VF-{suffix}", Slug = category.Slug, Name = title, BasePrice = 250_000 + index * 25_000,
                Summary = "Áo thun cổ tròn phom regular.", ThumbnailUrl = imagePath, GalleryJson = JsonSerializer.Serialize(new[] { imagePath }),
                SizesJson = JsonSerializer.Serialize(new[] { Sizes[index % Sizes.Length] }), ColorsJson = "[{\"name\":\"Trắng\",\"hex\":\"#f4f3ed\"}]" };
            image.ProductId = product.Id;
            var cost = decimal.Round(product.BasePrice * .55m);
            var sku = new VfitProductVariantSku { ProductId = product.Id, SkuCode = product.Code + "-WHT", Size = Sizes[index % Sizes.Length],
                ColorName = "Trắng", ColorHex = "#f4f3ed", StockQty = 11, AverageCost = cost, ReorderPoint = 3 };
            var receipt = new VfitStockReceipt { ReceiptCode = $"PN-{suffix}", SupplierName = "Xưởng may mẫu", WarehouseLocation = "Kho chính",
                Status = "Completed", TotalQuantity = 12, TotalCost = 12 * cost, CreatedAtUtc = createdAt.AddDays(-1), CompletedAtUtc = createdAt.AddDays(-1) };
            var order = new VfitOrder { OrderCode = $"VFORDER-{suffix}", CustomerName = $"Khách Studio {number:00}", CustomerPhone = $"090030{number:0000}",
                ShippingAddress = "Địa chỉ mẫu, TP. Hồ Chí Minh", DeliveryMethod = "StandardShipping", ShippingCarrier = "GHN", TrackingNumber = $"VF-{suffix}",
                ShippingFee = 25_000, SubTotal = product.BasePrice, GrandTotal = product.BasePrice + 25_000, PaymentMethod = "BankVietQr", PaymentStatus = "Paid",
                OrderStatus = "Delivered", IsDemo = true, CreatedAtUtc = createdAt, PaidAtUtc = createdAt.AddMinutes(15), DeliveredAtUtc = createdAt.AddDays(1) };
            var line = new VfitOrderItem { OrderId = order.Id, ProductId = product.Id, VariantSkuId = sku.Id, ProductName = product.Name, SkuCode = sku.SkuCode,
                Size = sku.Size, ColorName = sku.ColorName, ColorHex = sku.ColorHex, ThumbnailUrl = imagePath, UnitPrice = product.BasePrice, LineTotal = product.BasePrice, Quantity = 1 };
            var bill = new VfitBill { BillNumber = $"HD-{suffix}", OrderId = order.Id, OrderCode = order.OrderCode, CustomerName = order.CustomerName,
                CustomerPhone = order.CustomerPhone, ShippingAddress = order.ShippingAddress, PaymentMethod = order.PaymentMethod, PaymentStatus = order.PaymentStatus,
                SubTotal = order.SubTotal, ShippingFee = order.ShippingFee, GrandTotal = order.GrandTotal, PaidAmount = order.GrandTotal, IssuedAtUtc = order.PaidAtUtc.Value };
            context.AddRange(category, product, image, sku, receipt, order, line, bill,
                new VfitStockReceiptItem { ReceiptId = receipt.Id, VariantSkuId = sku.Id, ProductId = product.Id, ProductName = title, SkuCode = sku.SkuCode,
                    Size = sku.Size, ColorName = sku.ColorName, Quantity = 12, UnitCost = cost, LineTotal = 12 * cost },
                Movement(sku, "Import", "Receipt", receipt.ReceiptCode, createdAt.AddDays(-1), 0, 12, 0, 0),
                Movement(sku, "ReserveHold", "Order", order.OrderCode, createdAt, 12, 12, 0, 1),
                Movement(sku, "SaleOut", "Order", order.OrderCode, order.PaidAtUtc.Value, 12, 11, 1, 0),
                new VfitOrderShipmentLog { OrderId = order.Id, ToStatus = "Pending", ActorName = "Khách hàng", CreatedAtUtc = createdAt },
                new VfitOrderShipmentLog { OrderId = order.Id, FromStatus = "Shipping", ToStatus = "Delivered", Carrier = order.ShippingCarrier,
                    TrackingNumber = order.TrackingNumber, ActorName = "Studio", CreatedAtUtc = order.DeliveredAtUtc.Value },
                new VfitBillDetail { BillId = bill.Id, OrderItemId = line.Id, ProductId = product.Id, VariantSkuId = sku.Id, SkuCode = sku.SkuCode,
                    ItemName = title, Size = sku.Size, ColorName = sku.ColorName, Quantity = 1, UnitPrice = line.UnitPrice, LineTotal = line.LineTotal },
                new VfitPaymentTransaction { OrderId = order.Id, BillId = bill.Id, TransactionCode = $"PAY-{suffix}", OrderCode = order.OrderCode,
                    Channel = order.PaymentMethod, ProviderName = "Tài khoản mẫu", DestinationAccount = "000000000000", Amount = order.GrandTotal,
                    TransferMemo = order.OrderCode, ProviderTransId = $"BANK-{suffix}", CustomerPhone = order.CustomerPhone,
                    Status = "Verified", CreatedAtUtc = createdAt, VerifiedAtUtc = order.PaidAtUtc });
        }
    }

    private static VfitInventoryLedger Movement(VfitProductVariantSku sku, string kind, string referenceType, string code, DateTime createdAt,
        int beforeStock, int afterStock, int beforeReserved, int afterReserved) => new()
    {
        VariantSkuId = sku.Id, SkuCode = sku.SkuCode, MovementType = kind, ReferenceType = referenceType, ReferenceCode = code, CreatedAtUtc = createdAt,
        BeforeStockQty = beforeStock, AfterStockQty = afterStock, DeltaQty = afterStock - beforeStock, BeforeReservedQty = beforeReserved, AfterReservedQty = afterReserved,
    };
}
