namespace OnePortal.VerificationSeed;

using System.Security.Cryptography;
using OnePortal.Domain.Entities.Restaurant;
using OnePortal.Persistence;

internal static class RestaurantDemoData
{
    private static readonly (string Name, string Ingredient, string Image)[] Dishes =
    [
        ("Bò nướng", "Thịt bò", "bo"), ("Gà nướng", "Thịt gà", "ga"), ("Mực nướng", "Mực tươi", "muc"),
        ("Nem nướng", "Thịt heo", "nem"), ("Gỏi rau củ", "Rau theo mùa", "goi"),
    ];
    private static readonly string[] Flavors = ["vị truyền thống", "sốt tiêu", "sốt nhà hàng", "vị cay nhẹ"];

    internal static Task AddAsync(ApplicationDbContext context, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        for (var index = 0; index < DemoDataSeed.MinimumRows; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var number = index + 1;
            var (name, ingredientName, image) = Dishes[index % Dishes.Length];
            var flavor = Flavors[index / Dishes.Length];
            var category = new MenuCategory { Name = $"{name} · {flavor}", SortOrder = 10 + index };
            var table = new DiningTable { Code = $"DM{number:00}", Area = index % 2 == 0 ? "Sân vườn" : "Trong nhà", Seats = 4 + index % 3 };
            var ingredient = new Ingredient { Code = $"NL-DEMO-{number:00}", Name = $"{ingredientName} ({flavor})", Unit = "kg", OnHand = 9.6m, ReorderLevel = 2 };
            var item = new MenuItem { CategoryId = category.Id, Name = $"{name} {flavor}", ImagePath = $"/restaurant/{image}.webp",
                Description = $"Món {flavor}, phục vụ cùng rau và nước chấm.", Price = 125_000 + number * 5_000 };
            var stockReceipt = new StockDocument { RequestId = Guid.NewGuid(), RequestHash = $"demo-in-{number:00}", Kind = StockDocumentKind.Receipt,
                Reference = $"PN-DEMO-{number:00}", Note = "Tồn kho đầu kỳ", CreatedAtUtc = now.AddDays(-index - 2) };
            var sale = new StockDocument { RequestId = Guid.NewGuid(), RequestHash = $"demo-sale-{number:00}", Kind = StockDocumentKind.Sale,
                Reference = $"HD-DEMO-{number:00}", DiningTableId = table.Id, CreatedAtUtc = now.AddDays(-index - 1), Total = 2 * item.Price };
            var startsAt = now.Date.AddDays(2 + index).AddHours(11);
            context.AddRange(category, table, ingredient, item, stockReceipt, sale,
                new RecipeLine { MenuItemId = item.Id, IngredientId = ingredient.Id, Quantity = .2m },
                new TableReservation { Code = $"RS-DEMO-{number:00}", RequestId = Guid.NewGuid(), TrackingHash = RandomNumberGenerator.GetHexString(64),
                    Name = $"Khách dùng bữa {number:00}", Phone = $"090000{number:0000}", Guests = 4, DiningTableId = table.Id,
                    Status = ReservationStatus.Confirmed, StartsAtUtc = startsAt, EndsAtUtc = startsAt.AddMinutes(90), CreatedAtUtc = now.AddDays(-index), IsDemo = true },
                new StockLine { StockDocumentId = stockReceipt.Id, IngredientId = ingredient.Id, IngredientName = ingredient.Name, Unit = ingredient.Unit, Delta = 10, BalanceAfter = 10 },
                new StockLine { StockDocumentId = sale.Id, IngredientId = ingredient.Id, IngredientName = ingredient.Name, Unit = ingredient.Unit, Delta = -.4m, BalanceAfter = ingredient.OnHand },
                new SaleLine { StockDocumentId = sale.Id, MenuItemId = item.Id, MenuItemName = item.Name, Quantity = 2, UnitPrice = item.Price });
        }
        return Task.CompletedTask;
    }
}
