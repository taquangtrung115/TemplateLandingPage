namespace OnePortal.Persistence.Initialization;

using Microsoft.EntityFrameworkCore;
using OnePortal.Domain.Entities.Restaurant;

public sealed class RestaurantFoundationSeed(bool includeSamples = false) : ITenantSeedStep
{
    public string AppKey => "restaurant";
    public string Key => "restaurant-demo";
    public int Version => 1;

    #region Sample branch and catalog
    public async Task ApplyAsync(ApplicationDbContext context, string tenantName, CancellationToken cancellationToken)
    {
        if (await context.RestaurantProfiles.AnyAsync(cancellationToken)) return;

        if (!includeSamples)
        {
            context.RestaurantProfiles.Add(new RestaurantProfile { Name = tenantName });
            return;
        }
        context.RestaurantProfiles.Add(new RestaurantProfile { Name = "Bếp Than", Address = "TP. Hồ Chí Minh · Chi nhánh mẫu" });
        var categories = new[]
        {
            new MenuCategory { Name = "Khai vị", SortOrder = 10 },
            new MenuCategory { Name = "Món nướng", SortOrder = 20 },
            new MenuCategory { Name = "Lẩu", SortOrder = 30 },
            new MenuCategory { Name = "Đồ uống", SortOrder = 40 }
        };
        context.RestaurantMenuCategories.AddRange(categories);

        var tables = new[]
        {
            new DiningTable { Code = "A01", Area = "Sân trước", Seats = 4 },
            new DiningTable { Code = "A02", Area = "Sân trước", Seats = 4 },
            new DiningTable { Code = "A03", Area = "Sân trước", Seats = 6 },
            new DiningTable { Code = "B01", Area = "Trong nhà", Seats = 4 },
            new DiningTable { Code = "B02", Area = "Trong nhà", Seats = 8 },
            new DiningTable { Code = "P01", Area = "Phòng riêng", Seats = 12 }
        };
        context.RestaurantDiningTables.AddRange(tables);

        var ingredients = new[]
        {
            Ingredient("BO", "Bắp bò", "kg", 8, 2),
            Ingredient("GA", "Gà ta", "kg", 10, 3),
            Ingredient("TOM", "Tôm sú", "kg", 7, 2),
            Ingredient("MUC", "Mực ống", "kg", 6, 2),
            Ingredient("RAU", "Rau thơm và rau lẩu", "kg", 5, 2),
            Ingredient("GIA-VI", "Xốt và gia vị bếp", "lít", 4, 1),
            Ingredient("CUON", "Nem cuốn", "phần", 25, 8),
            Ingredient("BIA", "Bia lager", "lon", 48, 12),
            Ingredient("CHANH", "Chanh tươi", "kg", 1.2m, 1.5m),
            Ingredient("SODA", "Soda", "chai", 36, 8)
        };
        context.RestaurantIngredients.AddRange(ingredients);

        var nem = AddDish(context, categories[0], "Nem cuốn giòn", "Nem cuốn chiên, rau thơm và nước chấm chua ngọt.", "nem", 89000,
            (ingredients[6], 1), (ingredients[4], .08m), (ingredients[5], .03m));
        AddDish(context, categories[0], "Gỏi tôm rau thơm", "Tôm sú trộn rau thơm, chanh và xốt mắm.", "goi", 149000,
            (ingredients[2], .2m), (ingredients[4], .15m), (ingredients[8], .03m));
        AddDish(context, categories[1], "Bắp bò nướng sả", "Bắp bò ướp sả, nướng than và dùng cùng rau thơm.", "bo", 219000,
            (ingredients[0], .25m), (ingredients[5], .05m), (ingredients[4], .05m));
        AddDish(context, categories[1], "Gà nướng muối ớt", "Gà ta nướng than, da giòn và muối ớt chanh.", "ga", 269000,
            (ingredients[1], .5m), (ingredients[5], .07m), (ingredients[8], .04m));
        AddDish(context, categories[1], "Mực nướng sa tế", "Mực ống nướng lửa lớn, chấm xốt sa tế.", "muc", 189000,
            (ingredients[3], .3m), (ingredients[5], .04m));
        AddDish(context, categories[2], "Lẩu hải sản chua cay", "Nồi lẩu tôm, mực và rau, dành cho 3–4 người.", "lau", 389000,
            (ingredients[2], .3m), (ingredients[3], .25m), (ingredients[4], .4m), (ingredients[5], .12m));
        var bia = AddDish(context, categories[3], "Bia lager", "Bia lon ướp lạnh.", null, 32000, (ingredients[7], 1));
        AddDish(context, categories[3], "Soda chanh", "Chanh tươi, soda và đá.", null, 45000, (ingredients[8], .1m), (ingredients[9], 1));

        var now = DateTime.UtcNow;
        AddStockHistory(context, ingredients, nem, bia, tables[0], now);
        var local = DateOnly.FromDateTime(now.AddHours(7)).AddDays(1);
        var start = new DateTimeOffset(local.ToDateTime(new TimeOnly(18, 0)), TimeSpan.FromHours(7)).UtcDateTime;
        context.RestaurantReservations.AddRange(
            SampleReservation("01", "Khách mẫu A", 4, start, now, ReservationStatus.Pending),
            SampleReservation("02", "Khách mẫu B", 6, start.AddMinutes(30), now, ReservationStatus.Confirmed, tables[2].Id),
            SampleReservation("03", "Khách mẫu C", 4, start.AddDays(-2), now.AddDays(-3), ReservationStatus.Completed, tables[0].Id));
    }
    #endregion

    #region Sample stock history
    private static void AddStockHistory(ApplicationDbContext context, Ingredient[] ingredients, MenuItem nem, MenuItem bia,
        DiningTable table, DateTime now)
    {
        var receipt = new StockDocument { RequestId = Guid.NewGuid(), Kind = StockDocumentKind.Receipt,
            CreatedAtUtc = now.AddDays(-3), Reference = "TON-DAU", Note = "Hàng nhập mẫu đầu kỳ" };
        var issue = new StockDocument { RequestId = Guid.NewGuid(), Kind = StockDocumentKind.Issue,
            CreatedAtUtc = now.AddDays(-2), Reference = "BEP-01", Note = "Xuất chuẩn bị bếp" };
        var count = new StockDocument { RequestId = Guid.NewGuid(), Kind = StockDocumentKind.Count,
            CreatedAtUtc = now.AddDays(-1), Reference = "KK-01", Note = "Kiểm kê cuối ca" };
        var sale = new StockDocument { RequestId = Guid.NewGuid(), Kind = StockDocumentKind.Sale,
            CreatedAtUtc = now.AddHours(-4), DiningTableId = table.Id, Total = nem.Price + 2 * bia.Price, Note = "Đơn bán mẫu" };
        context.RestaurantStockDocuments.AddRange(receipt, issue, count, sale);
        foreach (var ingredient in ingredients) PostLine(context, receipt, ingredient, ingredient.OnHand, ingredient.OnHand);

        var sauce = ingredients[5];
        PostLine(context, issue, sauce, -.5m, sauce.OnHand - .5m);
        sauce.OnHand -= .5m;
        var lime = ingredients[8];
        PostLine(context, count, lime, -.1m, lime.OnHand - .1m);
        lime.OnHand -= .1m;

        foreach (var (ingredient, quantity) in new[] { (ingredients[6], 1m), (ingredients[4], .08m), (sauce, .03m), (ingredients[7], 2m) })
        {
            ingredient.OnHand -= quantity;
            PostLine(context, sale, ingredient, -quantity, ingredient.OnHand);
        }
        context.RestaurantSaleLines.AddRange(
            new SaleLine { StockDocumentId = sale.Id, MenuItemId = nem.Id, MenuItemName = nem.Name, UnitPrice = nem.Price, Quantity = 1 },
            new SaleLine { StockDocumentId = sale.Id, MenuItemId = bia.Id, MenuItemName = bia.Name, UnitPrice = bia.Price, Quantity = 2 });
    }

    private static void PostLine(ApplicationDbContext context, StockDocument document, Ingredient ingredient, decimal delta, decimal balance) =>
        context.RestaurantStockLines.Add(new StockLine { StockDocumentId = document.Id, IngredientId = ingredient.Id,
            IngredientName = ingredient.Name, Unit = ingredient.Unit, Delta = delta, BalanceAfter = balance });
    #endregion

    #region Seed record creation
    private static Ingredient Ingredient(string code, string name, string unit, decimal onHand, decimal reorderLevel) =>
        new() { Code = code, Name = name, Unit = unit, OnHand = onHand, ReorderLevel = reorderLevel };

    private static MenuItem AddDish(ApplicationDbContext context, MenuCategory category, string name, string description,
        string? image, long price, params (Ingredient Ingredient, decimal Quantity)[] ingredients)
    {
        var item = new MenuItem { CategoryId = category.Id, Name = name, Description = description,
            ImagePath = image is null ? "" : $"/restaurant/{image}.webp", Price = price };
        context.RestaurantMenuItems.Add(item);
        context.RestaurantRecipeLines.AddRange(ingredients.Select(line => new RecipeLine
        {
            MenuItemId = item.Id, IngredientId = line.Ingredient.Id, Quantity = line.Quantity
        }));
        return item;
    }

    private static TableReservation SampleReservation(string suffix, string name, int guests, DateTime start, DateTime created,
        ReservationStatus status, Guid? tableId = null) =>
        new() { Code = "BN-DEMO000000" + suffix, RequestId = Guid.NewGuid(), IsDemo = true, Name = name, Phone = "0900000000",
            Guests = guests, StartsAtUtc = start, EndsAtUtc = start.AddMinutes(90), CreatedAtUtc = created, Status = status,
            DiningTableId = tableId, Note = "Dữ liệu mẫu" };
    #endregion
}
