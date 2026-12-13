namespace OnePortal.Persistence.Initialization;

using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OnePortal.Application.Abstractions;
using OnePortal.Contract.Services.V1.VirtualFit.Catalog;
using OnePortal.Domain.Abstractions;
using OnePortal.Domain.Entities.VirtualFit;
using OnePortal.Persistence.Repositories.VirtualFit;

public sealed class VirtualFitFoundationSeed(bool includeSamples = false) : ITenantSeedStep
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly DateTime DemoDate = new(2026, 11, 28, 2, 0, 0, DateTimeKind.Utc);
    private static readonly (string Code, string Name, string Hex) White = ("WHT", "Trắng", "#f4f3ed");
    private static readonly (string Code, string Name, string Hex) Charcoal = ("CHR", "Than", "#434443");

    public string AppKey => "virtualfit";
    public string Key => "foundation";
    public int Version => 1;

    public async Task ApplyAsync(ApplicationDbContext context, string tenantName, CancellationToken cancellationToken)
    {
        if (!includeSamples)
        {
            if (!await context.VfitStorePaymentConfigs.AnyAsync(cancellationToken))
                context.VfitStorePaymentConfigs.Add(Own(context, new VfitStorePaymentConfig { StoreName = tenantName, UpdatedAtUtc = DateTime.UtcNow }));
            return;
        }
        if (!await context.VfitStorePaymentConfigs.AsNoTracking().AnyAsync(cancellationToken))
            context.VfitStorePaymentConfigs.Add(Own(context, new VfitStorePaymentConfig
            {
                StoreName = tenantName, MomoEnabled = true, MomoPartnerName = "Ví MoMo mẫu", MomoPhone = "0000000000",
                BankEnabled = true, BankCode = "MB", BankName = "MB Bank", BankAccountNumber = "000000000000",
                BankAccountName = "VIRTUALFIT DEMO", BankBranch = "Dữ liệu mẫu", IsDemo = true, UpdatedAtUtc = DemoDate,
            }));

        if (await context.VfitCategories.AsNoTracking().AnyAsync(cancellationToken)) return;
        var categories = new[]
        {
            Category("tops", "Tops", "Áo thun, sơ mi và lớp len nhẹ.", "top-basic-tee.png", 1),
            Category("bottoms", "Bottoms", "Phom suông, vải denim và quần may đo.", "bottoms-charcoal-trousers.png", 2),
            Category("outerwear", "Outerwear", "Áo khoác cho những ngày chuyển mùa.", "outerwear-cotton-jacket.jpg", 3),
            Category("shoes", "Shoes", "Sneakers da lộn và giày da thủ công.", "shoes-puma-suede.webp", 4),
            Category("accessories", "Accessories", "Đồng hồ, kính và đồ da.", "acc-watch.webp", 5),
        };
        foreach (var category in categories) Own(context, category);
        context.VfitCategories.AddRange(categories);

        var products = new[]
        {
            Product(0, "TEE", "basic-t-shirt", "Basic T-shirt", "Cotton jersey mềm, cổ tròn và phom regular.", "top-basic-tee.png", 1_090_000, White, 0),
            Product(0, "SWT", "basic-sweater", "Basic Sweater", "Cotton nỉ chải, bo gân mềm ở cổ tay và gấu áo.", "top-basic-sweater.png", 2_550_000, White, 1),
            Product(0, "LIN", "linen-shirt", "Linen Shirt", "Linen thoáng nhẹ, cổ bẻ và túi ngực.", "top-linen-shirt.png", 2_310_000, White, 2),
            Product(0, "HOD", "grey-hoodie", "Grey Hoodie", "Nỉ cotton xám, mũ rút dây và túi kangaroo.", "top-grey-hoodie.png", 2_670_000, ("GRY", "Xám", "#a3a3a3"), 3),
            Product(0, "RNG", "ringer-tee", "Ringer Tee", "Cotton jersey trắng với viền cổ và tay đen.", "top-ringer-tee.png", 1_330_000, ("WB", "Trắng viền đen", "#e8e7e2"), 4),
            Product(0, "NVY", "navy-crew-tee", "Navy Crew Tee", "Cotton dệt jersey xanh navy, vai vừa và cổ tròn.", "top-navy-tee.png", 1_190_000, ("NVY", "Navy", "#253149")),
            Product(1, "TRL", "charcoal-tailored-trousers", "Charcoal Tailored Trousers", "Quần tây than, ống suông có ly và đường gấp giữa.", "bottoms-charcoal-trousers.png", 1_890_000, Charcoal),
            Product(1, "DNM", "raw-selvedge-denim-jeans", "Raw Selvedge Denim Jeans", "Denim thô viền selvedge, ống thẳng.", "bottoms-jeans.jpg", 2_290_000, ("IND", "Indigo", "#29384e")),
            Product(2, "FLD", "minimalist-cotton-field-jacket", "Minimalist Cotton Field Jacket", "Cotton dày màu kaki với túi hộp phía trước.", "outerwear-cotton-jacket.jpg", 2_890_000, ("KHK", "Kaki", "#a59170")),
            Product(2, "CHK", "studio-check-overshirt", "Studio Check Overshirt", "Sơ mi khoác caro, vải dệt giữ phom.", "outerwear-check-shirt.webp", 2_490_000, ("CHK", "Caro", "#786a53")),
            Product(3, "SDE", "classic-suede-sneakers", "Classic Suede Sneakers", "Da lộn, lót êm và đế cao su.", "shoes-puma-suede.webp", 2_390_000, ("BLK", "Đen", "#2c2a27"), extraImage: "shoes-sneaker-classic.webp"),
            Product(3, "AIR", "air-high-top-trainers", "Air High-Top Trainers", "Sneakers cổ cao, đế đệm và dây buộc cổ điển.", "shoes-sneakers.webp", 2_790_000, ("CRM", "Kem", "#e3d9c4")),
            Product(3, "LOF", "handwoven-leather-loafers", "Handwoven Leather Loafers", "Giày lười bề mặt da đan và đế thấp.", "shoes-loafers.jpg", 3_190_000, ("BRN", "Nâu", "#5b3928")),
            Product(4, "WCH", "master-leather-strap-watch", "Master Leather Strap Watch", "Mặt số tối giản đi cùng dây da.", "acc-watch.webp", 2_850_000, ("BRN", "Nâu", "#604436")),
            Product(4, "SUN", "tortoise-club-sunglasses", "Tortoise Club Sunglasses", "Gọng vân đồi mồi và tròng kính màu trà.", "acc-sunglasses.webp", 1_490_000, ("TOR", "Đồi mồi", "#694532")),
            Product(4, "TOT", "structured-leather-tote", "Structured Leather Tote", "Túi tote đứng phom, có ngăn trong và quai dài.", "acc-leather-bag.webp", 3_490_000, ("BRN", "Nâu", "#654438"), extraImage: "acc-tote.jpg"),
        };

        var stock = new List<(VfitProduct Product, VfitProductVariantSku Sku, int InitialQuantity)>();
        for (var index = 0; index < products.Length; index++)
        {
            var (row, category, color) = products[index];
            row.CategoryId = categories[category].Id;
            row.SortOrder = index + 1;
            (string Size, (string Code, string Name, string Hex) Color)[] options = category switch
            {
                3 => [("39", color), ("40", color), ("41", color), ("42", color)],
                4 => [("FreeSize", color), ("FreeSize", ("STN", "Đá", "#b2a694")), ("FreeSize", ("OLV", "Olive", "#656a4e"))],
                _ => [("S", color), ("M", color), ("L", color), ("XL", category == 0 && index < 3 ? Charcoal : color)],
            };
            row.ColorsJson = JsonSerializer.Serialize(options.Select(option => option.Color).Distinct().Select(item => new VfitColor(item.Item2, item.Item3)), Json);
            row.SizesJson = JsonSerializer.Serialize(options.Select(option => option.Size).Distinct(), Json);
            context.VfitProducts.Add(Own(context, row));
            for (var option = 0; option < options.Length; option++)
            {
                var (size, shade) = options[option];
                var quantity = (index, option) switch { (2, 2) => 3, (12, 3) => 4, _ => 11 + (index * 13 + option * 7) % 35 };
                stock.Add((row, Own(context, new VfitProductVariantSku
                {
                    ProductId = row.Id, SkuCode = $"{row.Code}-{shade.Item1}-{size.ToUpperInvariant()}",
                    Size = size, ColorName = shade.Item2, ColorHex = shade.Item3, AverageCost = decimal.Round(row.BasePrice * .54m),
                }), quantity));
            }
        }
        context.VfitProductVariantSkus.AddRange(stock.Select(entry => entry.Sku));
        var receipt = Own(context, new VfitStockReceipt
        {
            ReceiptCode = "PN-20261128-0001", SupplierName = "Studio Supply • mẫu", WarehouseLocation = "Kho chính",
            Note = "Nhập tồn đầu kỳ VirtualFit", Status = "Completed", CreatedAtUtc = DemoDate.AddHours(-1), CompletedAtUtc = DemoDate,
        });
        foreach (var entry in stock)
        {
            var sku = entry.Sku;
            receipt.Items.Add(Own(context, new VfitStockReceiptItem
            {
                ReceiptId = receipt.Id, VariantSkuId = sku.Id, ProductId = sku.ProductId, ProductName = entry.Product.Name,
                SkuCode = sku.SkuCode, Size = sku.Size, ColorName = sku.ColorName, Quantity = entry.InitialQuantity,
                UnitCost = sku.AverageCost, LineTotal = entry.InitialQuantity * sku.AverageCost,
            }));
            context.VfitInventoryLedger.Add(Own(context, VirtualFitStore.ApplyMovement(sku, entry.InitialQuantity, 0, "Import", "Receipt",
                receipt.ReceiptCode, receipt.Note, DemoDate)));
        }
        receipt.TotalQuantity = receipt.Items.Sum(row => row.Quantity);
        receipt.TotalCost = receipt.Items.Sum(row => row.LineTotal);
        context.VfitStockReceipts.Add(receipt);
        SeedOrders(context, stock[1], stock[4], stock[9]);
    }

    private static void SeedOrders(ApplicationDbContext context, (VfitProduct Product, VfitProductVariantSku Sku, int InitialQuantity) first,
        (VfitProduct Product, VfitProductVariantSku Sku, int InitialQuantity) second, (VfitProduct Product, VfitProductVariantSku Sku, int InitialQuantity) pending)
    {
        var delivered = DemoOrder(context, "VF-20261128-0001", "Khách mẫu Studio", "0900000001", "MoMo", DemoDate.AddHours(1), first, second);
        delivered.OrderStatus = "Delivered";
        delivered.PaymentStatus = "Paid";
        delivered.PaidAtUtc = DemoDate.AddHours(2);
        delivered.DeliveredAtUtc = DemoDate.AddHours(6);
        delivered.TrackingNumber = "VF-DEMO-0001";
        string? previous = null;
        var step = 0;
        foreach (var state in new[] { "Pending", "Confirmed", "Packing", "Shipping", "Delivered" })
        {
            var log = VirtualFitStore.Shipment(delivered, previous, state, null, "Studio", state == "Delivered" ? delivered.DeliveredAtUtc.Value : delivered.CreatedAtUtc.AddHours(step++));
            if (state is not ("Shipping" or "Delivered")) log.TrackingNumber = null;
            delivered.ShipmentLogs.Add(Own(context, log));
            previous = state;
        }
        foreach (var sku in new[] { first.Sku, second.Sku })
            context.VfitInventoryLedger.Add(Own(context, VirtualFitStore.ApplyMovement(sku, -1, -1, "SaleOut", "Order",
                delivered.OrderCode, null, delivered.CreatedAtUtc.AddHours(3))));
        var bill = Own(context, VirtualFitStore.CreateBill(delivered, "HD-20261128-0001", delivered.PaidAtUtc.Value));
        foreach (var line in bill.Details) Own(context, line);
        context.VfitBills.Add(bill);
        context.VfitPaymentTransactions.Add(Own(context, new VfitPaymentTransaction
        {
            TransactionCode = "PAY-20261128-0001", OrderId = delivered.Id, BillId = bill.Id, OrderCode = delivered.OrderCode,
            Channel = "MoMo", ProviderName = "Ví MoMo mẫu", DestinationAccount = "0000000000", Amount = delivered.GrandTotal,
            TransferMemo = delivered.OrderCode + " MOMO", ProviderTransId = "MOMO-DEMO-0001", CustomerPhone = delivered.CustomerPhone,
            Status = "Verified", StaffNote = "Đối soát mẫu", CreatedAtUtc = delivered.CreatedAtUtc, VerifiedAtUtc = delivered.PaidAtUtc,
        }));

        var waiting = DemoOrder(context, "VF-20261128-0002", "Khách mẫu VietQR", "0900000002", "BankVietQr", DemoDate.AddHours(3), pending);
        waiting.PaymentStatus = "PendingVerify";
        waiting.ShipmentLogs.Add(Own(context, VirtualFitStore.Shipment(waiting, null, "Pending", null, "Studio", waiting.CreatedAtUtc)));
        context.VfitPaymentTransactions.Add(Own(context, new VfitPaymentTransaction
        {
            TransactionCode = "PAY-20261128-0002", OrderId = waiting.Id, OrderCode = waiting.OrderCode, Channel = "BankVietQr",
            ProviderName = "MB Bank", DestinationAccount = "000000000000", Amount = waiting.GrandTotal, TransferMemo = waiting.OrderCode + " BANK",
            CustomerPhone = waiting.CustomerPhone, Note = "Giao dịch mẫu chờ đối soát", CreatedAtUtc = waiting.CreatedAtUtc,
        }));
    }

    private static VfitOrder DemoOrder(ApplicationDbContext context, string code, string buyer, string phone, string channel, DateTime created,
        params (VfitProduct Product, VfitProductVariantSku Sku, int InitialQuantity)[] entries)
    {
        var order = Own(context, new VfitOrder
        {
            OrderCode = code, CustomerName = buyer, CustomerPhone = phone, ShippingAddress = "Showroom VirtualFit, TP. Hồ Chí Minh",
            DeliveryMethod = "StandardShipping", ShippingCarrier = "GHN", ShippingFee = 25_000, PaymentMethod = channel,
            IsDemo = true, CreatedAtUtc = created,
        });
        foreach (var (product, sku, _) in entries)
        {
            order.Items.Add(Own(context, new VfitOrderItem
            {
                OrderId = order.Id, ProductId = product.Id, VariantSkuId = sku.Id, ProductName = product.Name, SkuCode = sku.SkuCode,
                Size = sku.Size, ColorName = sku.ColorName, ColorHex = sku.ColorHex, ThumbnailUrl = product.ThumbnailUrl,
                UnitPrice = product.BasePrice, Quantity = 1, LineTotal = product.BasePrice,
            }));
            context.VfitInventoryLedger.Add(Own(context, VirtualFitStore.ApplyMovement(sku, 0, 1, "ReserveHold", "Order", code, null, created)));
        }
        order.SubTotal = order.Items.Sum(row => row.LineTotal);
        order.GrandTotal = order.SubTotal + order.ShippingFee;
        context.VfitOrders.Add(order);
        return order;
    }

    private static T Own<T>(ApplicationDbContext context, T row) where T : ITenantEntity
    {
        row.AssignTenant(context.CurrentTenantId);
        return row;
    }

    private static VfitCategory Category(string slug, string name, string description, string image, int sort) =>
        new() { Slug = slug, Name = name, Description = description, ImageUrl = Asset(image), SortOrder = sort };

    private static (VfitProduct, int, (string, string, string)) Product(int category, string code, string slug, string name, string description,
        string image, decimal price, (string, string, string) color, int tryOn = -1, string? extraImage = null)
    {
        decimal[] garmentColumns = [1.42m, 50, 98.58m];
        return (new VfitProduct
        {
            Code = "VF-" + code, Slug = slug, Name = name, Summary = description, Description = description, BasePrice = price,
            ThumbnailUrl = Asset(image), GalleryJson = JsonSerializer.Serialize(extraImage is null ? new[] { Asset(image) } : [Asset(image), Asset(extraImage)], Json),
            TryOnEnabled = tryOn >= 0, IsFeatured = tryOn >= 0, TryOnModelX = tryOn >= 0 ? tryOn * 25 : 0,
            TryOnGarmentX = tryOn >= 0 ? garmentColumns[tryOn % 3] : 0, TryOnGarmentY = tryOn < 3 ? 2.78m : 97.22m,
        }, category, color);
    }

    private static string Asset(string image) => "/assets/virtualfit/" + image;
}
