namespace OnePortal.Application.Abstractions;

using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Restaurant.Catalog;
using OnePortal.Contract.Services.V1.Restaurant.Reservations;
using OnePortal.Contract.Services.V1.Restaurant.Stock;

public interface IRestaurantStore
{
    Task<Result<PublicMenuView>> GetPublicMenuAsync(CancellationToken cancellationToken);
    Task<Result<IReadOnlyList<IngredientView>>> GetIngredientsAsync(CancellationToken cancellationToken);
    Task<Result<SaleOptionsView>> GetSaleOptionsAsync(CancellationToken cancellationToken);
    Task<Result<CatalogView>> GetCatalogAsync(CancellationToken cancellationToken);
    Task<Result<ProfileView>> SaveProfileAsync(ProfileInput input, CancellationToken cancellationToken);
    Task<Result<Guid>> SaveCategoryAsync(Guid id, CategoryInput input, CancellationToken cancellationToken);
    Task<Result<Guid>> SaveTableAsync(Guid id, TableInput input, CancellationToken cancellationToken);
    Task<Result<Guid>> SaveIngredientAsync(Guid id, IngredientInput input, CancellationToken cancellationToken);
    Task<Result<Guid>> SaveDishAsync(Guid id, DishInput input, CancellationToken cancellationToken);
    Task<Result<GuestReservationView>> TrackReservationAsync(TrackReservationInput input, CancellationToken cancellationToken);
    Task<Result<IReadOnlyList<TableView>>> GetAvailableTablesAsync(Guid id, CancellationToken cancellationToken);
    Task<Result<ReservationPage>> GetReservationsAsync(DateOnly? date, string? status, int page, string? search, CancellationToken cancellationToken);
    Task<Result<GuestReservationView>> CreateReservationAsync(CreateReservationInput input, CancellationToken cancellationToken);
    Task<Result<ReservationView>> ChangeReservationAsync(Guid id, ChangeReservationInput input, CancellationToken cancellationToken);
    Task<Result<FloorView>> GetFloorAsync(CancellationToken cancellationToken);
    Task<Result<ReservationView>> SeatWalkInAsync(SeatWalkInInput input, CancellationToken cancellationToken);
    Task<Result<StockPage>> GetStockDocumentsAsync(string? kind, int page, Guid? ingredientId, CancellationToken cancellationToken);
    Task<Result<StockDocumentView>> GetStockDocumentAsync(Guid id, CancellationToken cancellationToken);
    Task<Result<Guid>> PostStockAsync(PostStockInput input, CancellationToken cancellationToken);
    Task<Result<Guid>> PostSaleAsync(PostSaleInput input, CancellationToken cancellationToken);
    Task<Result<Guid>> ReverseSaleAsync(Guid id, ReverseSaleInput input, CancellationToken cancellationToken);
}
