namespace OnePortal.Persistence.Repositories.Restaurant;

using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Restaurant.Catalog;
using OnePortal.Domain.Entities.Restaurant;

public sealed partial class RestaurantStore
{
    #region Catalog queries
    public async Task<Result<PublicMenuView>> GetPublicMenuAsync(CancellationToken ct)
    {
        var profile = await LoadProfileAsync(ct);
        if (profile is null) return Missing<PublicMenuView>();

        return Result.Success(new PublicMenuView(
            View(profile), await LoadCategoriesAsync(true, ct), await LoadDishesAsync(true, ct),
            await LoadTablesAsync(true, ct)));
    }

    public async Task<Result<CatalogView>> GetCatalogAsync(CancellationToken ct)
    {
        var profile = await LoadProfileAsync(ct);
        if (profile is null) return Missing<CatalogView>();

        var ingredients = await LoadIngredientsAsync(ct);
        var recipe = await database.RestaurantRecipeLines.AsNoTracking()
            .Select(row => new { row.MenuItemId, row.IngredientId, row.Quantity }).ToListAsync(ct);
        var recipes = recipe.GroupBy(row => row.MenuItemId).ToDictionary(group => group.Key,
            group => group.Select(row => new RecipePart(row.IngredientId, row.Quantity)).ToArray());

        return Result.Success(new CatalogView(
            View(profile), await LoadCategoriesAsync(false, ct), await LoadDishesAsync(false, ct),
            await LoadTablesAsync(false, ct), ingredients, recipes));
    }
    public async Task<Result<IReadOnlyList<IngredientView>>> GetIngredientsAsync(CancellationToken ct) =>
        Result.Success<IReadOnlyList<IngredientView>>(await LoadIngredientsAsync(ct));

    public async Task<Result<SaleOptionsView>> GetSaleOptionsAsync(CancellationToken ct) =>
        Result.Success(new SaleOptionsView(await LoadDishesAsync(true, ct), await LoadTablesAsync(true, ct)));
    #endregion

    #region Catalog commands
    public Task<Result<ProfileView>> SaveProfileAsync(ProfileInput input, CancellationToken ct)
    {
        if (!Required(input.Name, 100) || !Fits(input.Address, 240) || !Fits(input.Phone, 24) ||
            input.OpensAtMinute is < 0 or >= 1440 || input.ClosesAtMinute is < 1 or > 1440 ||
            input.BookingMinutes is < 30 or > 240 || input.BookingMinutes % 15 != 0 ||
            input.OpensAtMinute % 30 != 0 || input.ClosesAtMinute % 30 != 0 ||
            input.OpensAtMinute + input.BookingMinutes > input.ClosesAtMinute)
            return Task.FromResult(Invalid<ProfileView>("Kiểm tra tên quán, giờ mở cửa và thời lượng giữ bàn."));

        return WriteAsync(async () =>
        {
            var profile = await database.RestaurantProfiles.SingleOrDefaultAsync(ct);
            if (profile is null) return Missing<ProfileView>();
            profile.Name = input.Name!.Trim();
            profile.Address = input.Address?.Trim() ?? "";
            profile.Phone = input.Phone?.Trim() ?? "";
            profile.OpensAtMinute = input.OpensAtMinute;
            profile.ClosesAtMinute = input.ClosesAtMinute;
            profile.BookingMinutes = input.BookingMinutes;
            return Result.Success(View(profile));
        }, ct);
    }

    public Task<Result<Guid>> SaveCategoryAsync(Guid id, CategoryInput input, CancellationToken ct)
    {
        if (!Required(input.Name, 80) || input.SortOrder is < 0 or > 9999)
            return Task.FromResult(Invalid<Guid>("Nhập tên nhóm món và thứ tự hợp lệ."));

        return WriteAsync(async () =>
        {
            var name = input.Name!.Trim();
            var category = id == Guid.Empty ? new MenuCategory() :
                await database.RestaurantMenuCategories.SingleOrDefaultAsync(row => row.Id == id, ct);
            if (category is null) return Missing<Guid>();
            if (await database.RestaurantMenuCategories.AsNoTracking().AnyAsync(row => row.Id != category.Id && row.Name == name, ct))
                return Conflict<Guid>("Tên nhóm món đã được sử dụng.");

            category.Name = name;
            category.SortOrder = input.SortOrder;
            category.IsActive = input.IsActive;
            if (id == Guid.Empty) database.RestaurantMenuCategories.Add(category);
            return Result.Success(category.Id);
        }, ct);
    }

    public Task<Result<Guid>> SaveTableAsync(Guid id, TableInput input, CancellationToken ct)
    {
        if (!Required(input.Code, 24) || !Required(input.Area, 80) || input.Seats is < 1 or > 100)
            return Task.FromResult(Invalid<Guid>("Nhập mã bàn, khu vực và sức chứa từ 1 đến 100 khách."));

        return WriteAsync(async () =>
        {
            var code = input.Code!.Trim().ToUpperInvariant();
            var table = id == Guid.Empty ? new DiningTable() :
                await database.RestaurantDiningTables.SingleOrDefaultAsync(row => row.Id == id, ct);
            if (table is null) return Missing<Guid>();
            if (await database.RestaurantDiningTables.AsNoTracking().AnyAsync(row => row.Id != table.Id && row.Code == code, ct))
                return Conflict<Guid>("Mã bàn đã được sử dụng.");

            var now = DateTime.UtcNow;
            if (id != Guid.Empty && (!input.IsActive || input.Seats < table.Seats) &&
                await database.RestaurantReservations.AsNoTracking().AnyAsync(row => row.DiningTableId == table.Id &&
                    (row.Status == ReservationStatus.Seated || (row.Status == ReservationStatus.Confirmed && row.EndsAtUtc > now)) &&
                    (!input.IsActive || row.Guests > input.Seats), ct))
                return Conflict<Guid>("Hãy đổi bàn cho các lượt đặt liên quan trước khi sửa sức chứa hoặc ngừng sử dụng.");

            table.Code = code;
            table.Area = input.Area!.Trim();
            table.Seats = input.Seats;
            table.IsActive = input.IsActive;
            if (id == Guid.Empty) database.RestaurantDiningTables.Add(table);
            return Result.Success(table.Id);
        }, ct);
    }

    public Task<Result<Guid>> SaveIngredientAsync(Guid id, IngredientInput input, CancellationToken ct)
    {
        if (!Required(input.Code, 24) || !Required(input.Name, 100) || !Required(input.Unit, 16) || !IsQuantity(input.ReorderLevel))
            return Task.FromResult(Invalid<Guid>("Kiểm tra mã, tên, đơn vị và ngưỡng tồn của nguyên liệu."));

        return WriteAsync(async () =>
        {
            var code = input.Code!.Trim().ToUpperInvariant();
            var ingredient = id == Guid.Empty ? new Ingredient() :
                await database.RestaurantIngredients.SingleOrDefaultAsync(row => row.Id == id, ct);
            if (ingredient is null) return Missing<Guid>();
            if (await database.RestaurantIngredients.AsNoTracking().AnyAsync(row => row.Id != ingredient.Id && row.Code == code, ct))
                return Conflict<Guid>("Mã nguyên liệu đã được sử dụng.");
            var unit = input.Unit!.Trim();
            if (id != Guid.Empty && unit != ingredient.Unit &&
                (ingredient.OnHand != 0 || await database.RestaurantStockLines.AsNoTracking().AnyAsync(row => row.IngredientId == id, ct) ||
                 await database.RestaurantRecipeLines.AsNoTracking().AnyAsync(row => row.IngredientId == id, ct)))
                return Conflict<Guid>("Tạo mã nguyên liệu mới khi cần đổi đơn vị đã dùng trong kho hoặc định lượng.");
            if (id != Guid.Empty && ingredient.IsActive && !input.IsActive)
            {
                var inUse = from recipe in database.RestaurantRecipeLines.AsNoTracking()
                            join item in database.RestaurantMenuItems.AsNoTracking() on recipe.MenuItemId equals item.Id
                            where recipe.IngredientId == id && item.IsActive
                            select recipe.Id;
                if (await inUse.AnyAsync(ct)) return Conflict<Guid>("Cập nhật định lượng của món đang bán trước khi ngừng sử dụng nguyên liệu.");
                if (ingredient.OnHand != 0) return Conflict<Guid>("Đưa tồn kho về 0 trước khi ngừng sử dụng nguyên liệu.");
            }

            ingredient.Code = code;
            ingredient.Name = input.Name!.Trim();
            ingredient.Unit = unit;
            ingredient.ReorderLevel = input.ReorderLevel;
            ingredient.IsActive = input.IsActive;
            if (id == Guid.Empty) database.RestaurantIngredients.Add(ingredient);
            return Result.Success(ingredient.Id);
        }, ct);
    }

    public Task<Result<Guid>> SaveDishAsync(Guid id, DishInput input, CancellationToken ct)
    {
        var recipe = input.Recipe ?? [];
        var imagePath = input.ImagePath?.Trim() ?? "";
        if (!Required(input.Name, 100) || !Fits(input.Description, 400) || !Fits(imagePath, 240) ||
            !IsImagePath(imagePath) || input.Price is < 0 or > 1_000_000_000 ||
            recipe.Count > MaxLines || (input.IsActive && recipe.Count == 0) ||
            recipe.Any(line => line is null || line.Quantity <= 0 || !IsQuantity(line.Quantity)) ||
            recipe.Select(line => line.IngredientId).Distinct().Count() != recipe.Count)
            return Task.FromResult(Invalid<Guid>("Kiểm tra tên món, giá, ảnh và định lượng. Món đang bán cần có định lượng."));

        return WriteAsync(async () =>
        {
            var dish = id == Guid.Empty ? new MenuItem() :
                await database.RestaurantMenuItems.SingleOrDefaultAsync(row => row.Id == id, ct);
            if (dish is null) return Missing<Guid>();
            if (!await database.RestaurantMenuCategories.AsNoTracking().AnyAsync(row => row.Id == input.CategoryId, ct))
                return Invalid<Guid>("Nhóm món không hợp lệ.");
            var name = input.Name!.Trim();
            if (await database.RestaurantMenuItems.AsNoTracking().AnyAsync(row => row.Id != dish.Id && row.CategoryId == input.CategoryId && row.Name == name, ct))
                return Conflict<Guid>("Tên món đã tồn tại trong nhóm này.");
            var ingredientIds = recipe.Select(line => line.IngredientId).ToArray();
            if (ingredientIds.Length > 0 && await database.RestaurantIngredients.AsNoTracking()
                .CountAsync(row => Enumerable.Contains(ingredientIds, row.Id) && (row.IsActive || !input.IsActive), ct) != ingredientIds.Length)
                return Invalid<Guid>("Kiểm tra các nguyên liệu được chọn.");

            dish.Name = name;
            dish.CategoryId = input.CategoryId;
            dish.Description = input.Description?.Trim() ?? "";
            dish.ImagePath = imagePath;
            dish.Price = input.Price;
            dish.IsActive = input.IsActive;
            if (id == Guid.Empty) database.RestaurantMenuItems.Add(dish);

            var existing = id == Guid.Empty ? [] : await database.RestaurantRecipeLines
                .Where(row => row.MenuItemId == id).ToDictionaryAsync(row => row.IngredientId, ct);
            foreach (var line in recipe)
            {
                if (existing.Remove(line.IngredientId, out var current)) current.Quantity = line.Quantity;
                else database.RestaurantRecipeLines.Add(new RecipeLine { MenuItemId = dish.Id, IngredientId = line.IngredientId, Quantity = line.Quantity });
            }
            // Recipes are configuration. Posted documents retain their ingredient quantities.
            database.RestaurantRecipeLines.RemoveRange(existing.Values);
            return Result.Success(dish.Id);
        }, ct);
    }
    #endregion

    #region Projections and validation
    private Task<RestaurantProfile?> LoadProfileAsync(CancellationToken ct) =>
        database.RestaurantProfiles.AsNoTracking().SingleOrDefaultAsync(ct);

    private Task<List<IngredientView>> LoadIngredientsAsync(CancellationToken ct) =>
        database.RestaurantIngredients.AsNoTracking().OrderBy(row => row.Name).ThenBy(row => row.Id)
            .Select(row => new IngredientView(row.Id, row.Code, row.Name, row.Unit, row.OnHand, row.ReorderLevel, row.IsActive))
            .ToListAsync(ct);

    private Task<List<CategoryView>> LoadCategoriesAsync(bool activeOnly, CancellationToken ct) =>
        database.RestaurantMenuCategories.AsNoTracking().Where(row => !activeOnly || row.IsActive)
            .OrderBy(row => row.SortOrder).ThenBy(row => row.Name)
            .Select(row => new CategoryView(row.Id, row.Name, row.SortOrder, row.IsActive)).ToListAsync(ct);

    private Task<List<DishView>> LoadDishesAsync(bool activeOnly, CancellationToken ct) =>
        database.RestaurantMenuItems.AsNoTracking().Where(row => !activeOnly ||
            (row.IsActive && database.RestaurantMenuCategories.Any(category => category.Id == row.CategoryId && category.IsActive)))
            .OrderBy(row => row.Name).ThenBy(row => row.Id)
            .Select(row => new DishView(row.Id, row.CategoryId, row.Name, row.Description, row.ImagePath, row.Price, row.IsActive))
            .ToListAsync(ct);

    private Task<List<TableView>> LoadTablesAsync(bool activeOnly, CancellationToken ct) =>
        database.RestaurantDiningTables.AsNoTracking().Where(row => !activeOnly || row.IsActive)
            .OrderBy(row => row.Area).ThenBy(row => row.Code)
            .Select(row => new TableView(row.Id, row.Code, row.Area, row.Seats, row.IsActive)).ToListAsync(ct);

    private static ProfileView View(RestaurantProfile row) =>
        new(row.Name, row.Address, row.Phone, row.OpensAtMinute, row.ClosesAtMinute, row.BookingMinutes);

    private static bool IsImagePath(string value) => value.Length == 0 ||
        Regex.IsMatch(value, @"^/restaurant/[a-z0-9-]+\.(webp|png|jpg|jpeg)$", RegexOptions.CultureInvariant) ||
        (Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == "https" && string.IsNullOrEmpty(uri.UserInfo));
    #endregion
}
