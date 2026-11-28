namespace OnePortal.Persistence.Repositories.Restaurant;

using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Restaurant.Stock;
using OnePortal.Domain.Entities.Restaurant;

public sealed partial class RestaurantStore
{
    #region Stock queries
    public async Task<Result<StockPage>> GetStockDocumentsAsync(string? kind, int page, Guid? ingredientId, CancellationToken ct)
    {
        if (page is < 1 or > 10000) return Invalid<StockPage>("Số trang không hợp lệ.");
        var query = database.RestaurantStockDocuments.AsNoTracking();
        if (!string.IsNullOrEmpty(kind))
        {
            if (!TryEnum<StockDocumentKind>(kind, out var filter))
                return Invalid<StockPage>("Loại phiếu không hợp lệ.");
            query = query.Where(row => row.Kind == filter);
        }
        if (ingredientId.HasValue)
            query = query.Where(document => database.RestaurantStockLines.Any(line =>
                line.StockDocumentId == document.Id && line.IngredientId == ingredientId.Value));

        var rows = await Summaries(query).OrderByDescending(row => row.Document.CreatedAtUtc).ThenBy(row => row.Document.Id)
            .Skip((page - 1) * PageSize).Take(PageSize + 1).ToListAsync(ct);
        return Result.Success(new StockPage(rows.Take(PageSize).Select(row => Summary(row.Document, row.TableCode, row.IsReversed)).ToArray(),
            rows.Count > PageSize));
    }

    public async Task<Result<StockDocumentView>> GetStockDocumentAsync(Guid id, CancellationToken ct)
    {
        var row = await Summaries(database.RestaurantStockDocuments.AsNoTracking().Where(document => document.Id == id)).SingleOrDefaultAsync(ct);
        if (row is null) return Missing<StockDocumentView>();

        var stock = await database.RestaurantStockLines.AsNoTracking().Where(line => line.StockDocumentId == id)
            .OrderBy(line => line.IngredientName).ThenBy(line => line.Id)
            .Select(line => new StockLineView(line.IngredientId, line.IngredientName, line.Unit, line.Delta, line.BalanceAfter)).ToListAsync(ct);
        var sales = await database.RestaurantSaleLines.AsNoTracking().Where(line => line.StockDocumentId == id)
            .OrderBy(line => line.MenuItemName).ThenBy(line => line.Id)
            .Select(line => new SaleLineView(line.MenuItemId, line.MenuItemName, line.Quantity, line.UnitPrice)).ToListAsync(ct);
        return Result.Success(new StockDocumentView(Summary(row.Document, row.TableCode, row.IsReversed), stock, sales));
    }
    #endregion

    #region Stock and sales commands
    public Task<Result<Guid>> PostStockAsync(PostStockInput input, CancellationToken ct)
    {
        var lines = input.Lines ?? [];
        if (!TryEnum<StockDocumentKind>(input.Kind, out var kind) ||
            kind is not (StockDocumentKind.Receipt or StockDocumentKind.Issue or StockDocumentKind.Count) ||
            input.RequestId == Guid.Empty || !Fits(input.Reference, 80) || !Fits(input.Note, 400) ||
            lines.Count is 0 or > MaxLines ||
            lines.Any(line => line is null || !IsQuantity(line.Quantity) || (kind != StockDocumentKind.Count && line.Quantity == 0)) ||
            lines.Select(line => line.IngredientId).Distinct().Count() != lines.Count)
            return Task.FromResult(Invalid<Guid>("Kiểm tra loại phiếu, danh sách nguyên liệu và số lượng."));

        var requestHash = Fingerprint(new { kind, reference = input.Reference?.Trim() ?? "", note = input.Note?.Trim() ?? "",
            lines = lines.OrderBy(line => line.IngredientId) });
        return WriteAsync(async () =>
        {
            var replay = await FindReplayAsync(input.RequestId, requestHash, ct);
            if (replay is not null) return replay;

            var ids = lines.Select(line => line.IngredientId).ToArray();
            var ingredients = await LoadIngredientsAsync(ids, ct);
            if (ingredients.Count != ids.Length)
                return Invalid<Guid>("Phiếu có nguyên liệu không hợp lệ hoặc đã ngừng sử dụng.");

            var document = NewDocument(input.RequestId, requestHash, kind, input.Note);
            document.Reference = input.Reference?.Trim() ?? "";
            var changes = lines.ToDictionary(line => line.IngredientId, line => kind switch
            {
                StockDocumentKind.Receipt => line.Quantity,
                StockDocumentKind.Issue => -line.Quantity,
                _ => line.Quantity - ingredients[line.IngredientId].OnHand
            });
            return ApplyStockChanges(document, ingredients, changes);
        }, ct);
    }

    public Task<Result<Guid>> PostSaleAsync(PostSaleInput input, CancellationToken ct)
    {
        var lines = input.Lines ?? [];
        if (input.RequestId == Guid.Empty || !Fits(input.Note, 400) || lines.Count is 0 or > MaxLines ||
            lines.Any(line => line is null || line.Quantity is < 1 or > 100) ||
            lines.Select(line => line.MenuItemId).Distinct().Count() != lines.Count)
            return Task.FromResult(Invalid<Guid>("Kiểm tra danh sách món và số lượng bán."));

        var requestHash = Fingerprint(new { kind = StockDocumentKind.Sale, input.DiningTableId, note = input.Note?.Trim() ?? "",
            lines = lines.OrderBy(line => line.MenuItemId) });
        return WriteAsync(async () =>
        {
            var replay = await FindReplayAsync(input.RequestId, requestHash, ct);
            if (replay is not null) return replay;
            if (input.DiningTableId.HasValue && !await database.RestaurantDiningTables.AsNoTracking()
                .AnyAsync(table => table.Id == input.DiningTableId && table.IsActive, ct))
                return Invalid<Guid>("Bàn bán hàng không hợp lệ.");

            var dishIds = lines.Select(line => line.MenuItemId).ToArray();
            var dishes = await database.RestaurantMenuItems.AsNoTracking()
                .Where(row => Enumerable.Contains(dishIds, row.Id) && row.IsActive &&
                    database.RestaurantMenuCategories.Any(category => category.Id == row.CategoryId && category.IsActive))
                .Select(row => new { row.Id, row.Name, row.Price }).ToDictionaryAsync(row => row.Id, ct);
            if (dishes.Count != dishIds.Length)
                return Conflict<Guid>("Một hoặc nhiều món không còn bán.");

            var recipe = await database.RestaurantRecipeLines.AsNoTracking().Where(row => Enumerable.Contains(dishIds, row.MenuItemId))
                .Select(row => new { row.MenuItemId, row.IngredientId, row.Quantity }).ToListAsync(ct);
            if (recipe.Select(row => row.MenuItemId).Distinct().Count() != dishIds.Length)
                return Conflict<Guid>("Hãy bổ sung định lượng cho tất cả món trước khi bán.");
            var quantities = lines.ToDictionary(line => line.MenuItemId, line => line.Quantity);
            var changes = recipe.GroupBy(row => row.IngredientId).ToDictionary(group => group.Key,
                group => -group.Sum(row => row.Quantity * quantities[row.MenuItemId]));
            var ingredients = await LoadIngredientsAsync(changes.Keys.ToArray(), ct);
            if (ingredients.Count != changes.Count)
                return Conflict<Guid>("Định lượng công thức có nguyên liệu đã ngừng sử dụng.");

            var document = NewDocument(input.RequestId, requestHash, StockDocumentKind.Sale, input.Note);
            document.DiningTableId = input.DiningTableId;
            document.Total = lines.Sum(line => dishes[line.MenuItemId].Price * line.Quantity);
            var result = ApplyStockChanges(document, ingredients, changes);
            if (result.IsFailure) return result;

            database.RestaurantSaleLines.AddRange(lines.Select(line => new SaleLine
            {
                StockDocumentId = document.Id,
                MenuItemId = line.MenuItemId,
                MenuItemName = dishes[line.MenuItemId].Name,
                UnitPrice = dishes[line.MenuItemId].Price,
                Quantity = line.Quantity
            }));
            return result;
        }, ct);
    }

    public Task<Result<Guid>> ReverseSaleAsync(Guid id, ReverseSaleInput input, CancellationToken ct)
    {
        if (input.RequestId == Guid.Empty || !Required(input.Note, 400))
            return Task.FromResult(Invalid<Guid>("Nhập lý do hủy đơn bán."));

        var requestHash = Fingerprint(new { kind = StockDocumentKind.SaleReversal, id, note = input.Note!.Trim() });
        return WriteAsync(async () =>
        {
            var replay = await FindReplayAsync(input.RequestId, requestHash, ct);
            if (replay is not null) return replay;

            var original = await database.RestaurantStockDocuments.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id, ct);
            if (original is null) return Missing<Guid>();
            if (original.Kind != StockDocumentKind.Sale || await database.RestaurantStockDocuments.AsNoTracking()
                .AnyAsync(row => row.ReversesId == id, ct))
                return Conflict<Guid>("Phiếu này không phải đơn bán đang có hiệu lực.");

            var changes = await database.RestaurantStockLines.AsNoTracking().Where(line => line.StockDocumentId == id)
                .ToDictionaryAsync(line => line.IngredientId, line => -line.Delta, ct);
            var ingredients = await LoadIngredientsAsync(changes.Keys.ToArray(), ct);
            if (ingredients.Count != changes.Count)
                return Conflict<Guid>("Bật lại các nguyên liệu liên quan trước khi hoàn kho.");
            var document = NewDocument(input.RequestId, requestHash, StockDocumentKind.SaleReversal, input.Note);
            document.ReversesId = original.Id;
            document.DiningTableId = original.DiningTableId;
            document.Total = -original.Total;
            return ApplyStockChanges(document, ingredients, changes);
        }, ct);
    }
    #endregion

    #region Ledger and consistency
    private sealed class SummaryRow
    {
        public required StockDocument Document { get; init; }
        public string? TableCode { get; init; }
        public bool IsReversed { get; init; }
    }

    private IQueryable<SummaryRow> Summaries(IQueryable<StockDocument> query) =>
        from row in query
        join table in database.RestaurantDiningTables.AsNoTracking() on row.DiningTableId equals (Guid?)table.Id into tables
        from table in tables.DefaultIfEmpty()
        select new SummaryRow
        {
            Document = row,
            TableCode = table == null ? null : table.Code,
            IsReversed = database.RestaurantStockDocuments.Any(other => other.ReversesId == row.Id)
        };

    private static StockSummaryView Summary(StockDocument row, string? tableCode, bool isReversed) =>
        new(row.Id, row.Kind.ToString(), row.Reference, row.Note, row.CreatedAtUtc, row.Total, tableCode, row.ReversesId, isReversed);

    private static string Fingerprint<T>(T value) => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(value)));

    private async Task<Result<Guid>?> FindReplayAsync(Guid requestId, string requestHash, CancellationToken ct)
    {
        var existing = await database.RestaurantStockDocuments.AsNoTracking().SingleOrDefaultAsync(row => row.RequestId == requestId, ct);
        if (existing is null) return null;
        return existing.RequestHash == requestHash && existing.CreatedByUserId == actor.UserId
            ? Result.Success(existing.Id) : Conflict<Guid>("Mã yêu cầu đã được sử dụng.");
    }

    private StockDocument NewDocument(Guid id, string requestHash, StockDocumentKind kind, string? note) => new()
    {
        RequestId = id,
        RequestHash = requestHash,
        Kind = kind,
        Note = note?.Trim() ?? "",
        CreatedAtUtc = DateTime.UtcNow,
        CreatedByUserId = actor.UserId
    };

    private Task<Dictionary<Guid, Ingredient>> LoadIngredientsAsync(Guid[] ids, CancellationToken ct) =>
        database.RestaurantIngredients.Where(row => Enumerable.Contains(ids, row.Id) && row.IsActive).ToDictionaryAsync(row => row.Id, ct);

    private Result<Guid> ApplyStockChanges(StockDocument document, Dictionary<Guid, Ingredient> ingredients,
        IReadOnlyDictionary<Guid, decimal> changes)
    {
        var ledger = new List<StockLine>(changes.Count);
        foreach (var (id, delta) in changes)
        {
            var ingredient = ingredients[id];
            var balance = ingredient.OnHand + delta;
            if (!IsQuantity(balance))
                return Conflict<Guid>($"Tồn kho của {ingredient.Name} không đủ hoặc vượt giới hạn.");

            ledger.Add(new StockLine
            {
                StockDocumentId = document.Id,
                IngredientId = id,
                IngredientName = ingredient.Name,
                Unit = ingredient.Unit,
                Delta = delta,
                BalanceAfter = balance
            });
        }

        foreach (var line in ledger)
            ingredients[line.IngredientId].OnHand = line.BalanceAfter;
        database.RestaurantStockDocuments.Add(document);
        database.RestaurantStockLines.AddRange(ledger);
        return Result.Success(document.Id);
    }
    #endregion
}
