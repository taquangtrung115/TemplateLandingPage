namespace OnePortal.VerificationSeed;

using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OnePortal.Domain.Entities.PhotoPrint;
using OnePortal.Persistence;

internal static class PhotoPrintDemoData
{
    private static readonly string[] Themes = ["Ảnh gia đình", "Ảnh kỷ niệm", "Ảnh du lịch", "Ảnh sự kiện", "Ảnh chân dung"];

    internal static async Task AddAsync(ApplicationDbContext context, Guid[] people, CancellationToken cancellationToken)
    {
        var catalog = await context.PhotoProducts.AsNoTracking().Where(item => item.IsActive && item.PrintSizesJson != "[]")
            .OrderBy(item => item.Code).ToListAsync(cancellationToken);
        var now = DateTime.UtcNow;
        for (var index = 0; index < DemoDataSeed.MinimumRows; index++)
        {
            var number = index + 1;
            var createdAt = now.AddDays(-index);
            var style = Themes[index % Themes.Length];
            var sample = catalog[index % catalog.Count];
            var name = $"{style} · Bộ {number:00}";
            var price = 18_000 + 2_000 * number;
            var sizes = JsonSerializer.Serialize(new[] { new { label = "10 × 15 cm", widthCm = 10, heightCm = 15, priceDeltaOrBase = price } });
            var category = new PhotoCategory { Name = name, Slug = $"photo-demo-{number:00}", ImageUrl = sample.ThumbnailUrl, SortOrder = 10 + index, IsActive = true };
            var product = new PhotoProduct { CategoryId = category.Id, Code = $"PP-DEMO-{number:00}", Name = name, Slug = $"print-demo-{number:00}",
                Description = $"Bộ ảnh in 10 × 15 cm dành cho {style.ToLowerInvariant()}.", ThumbnailUrl = sample.ThumbnailUrl, GalleryJson = sample.GalleryJson,
                PricingMode = "PerPrintSizeTier", BasePrice = price, PrintSizesJson = sizes, PaperOrSurfaceOptionsJson = sample.PaperOrSurfaceOptionsJson,
                ProductionHours = 48, IsActive = true, SupportsBatchUpload = true, MaxPhotosPerBatch = 50, CreatedAtUtc = createdAt, ModifiedAtUtc = createdAt };
            var quantity = 4 + index % 5;
            var total = quantity * price;
            var order = new PhotoOrder { OrderCode = $"PPDM-{number:00}", CustomerName = $"Khách in ảnh {number:00}", CustomerPhone = $"090010{number:0000}",
                CustomerEmail = $"print-{number:00}@example.test", CreatedByUserId = people[index], DeliveryMethod = "Pickup", PaymentMethod = "VietQr",
                Status = "Pending", PaymentStatus = "PendingVerify", CreatedAtUtc = createdAt, SubTotal = total, GrandTotal = total, TotalPhotoCount = quantity };
            context.AddRange(category, product, order,
                new PhotoDemo { LinkedProductId = product.Id, Title = name, StyleCategory = style, Description = product.Description,
                    PreviewImageUrl = product.ThumbnailUrl, WidthCm = 10, HeightCm = 15, FrameColor = "Trắng", IsActive = true, CreatedAtUtc = createdAt },
                new PhotoOrderItem { OrderId = order.Id, ProductId = product.Id, ProductName = product.Name, WidthCm = 10, HeightCm = 15,
                    SizeLabel = "10 × 15 cm", Quantity = quantity, UnitPrice = price, LineTotal = total, TurnaroundMode = "Standard", SendAlbumLater = true },
                new PhotoPaymentTransaction { Order = order, OrderId = order.Id, OrderCode = order.OrderCode, TransactionCode = $"PPPAY-{number:00}",
                    BankCode = "MB", BankName = "Tài khoản mẫu", BankAccountNumber = "000000000000", Amount = total, TransferMemo = order.OrderCode,
                    CustomerPhone = order.CustomerPhone, CreatedAtUtc = createdAt },
                new PhotoSupportRequest { TicketCode = $"PPSP-{number:00}", FullName = order.CustomerName, Phone = order.CustomerPhone, Email = order.CustomerEmail,
                    Topic = "Order", Priority = "Normal", OrderCode = order.OrderCode, Message = "Nhờ kiểm tra thời gian có thể nhận ảnh tại cửa hàng.",
                    Status = "New", CreatedByUserId = people[index], CreatedAtUtc = createdAt });
        }
    }
}
