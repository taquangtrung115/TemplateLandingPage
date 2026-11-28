namespace OnePortal.Contract.Services.V1.Restaurant.Catalog;

using OnePortal.Contract.Abstractions.Message;

public sealed record ProfileInput(string? Name, string? Address, string? Phone, int OpensAtMinute, int ClosesAtMinute, int BookingMinutes);
public sealed record CategoryInput(string? Name, int SortOrder, bool IsActive);
public sealed record TableInput(string? Code, string? Area, int Seats, bool IsActive);
public sealed record IngredientInput(string? Code, string? Name, string? Unit, decimal ReorderLevel, bool IsActive);
public sealed record DishInput(Guid CategoryId, string? Name, string? Description, string? ImagePath, long Price, bool IsActive, IReadOnlyList<RecipePart>? Recipe);

public sealed record SaveProfileCommand(ProfileInput Input) : ICommand<ProfileView>;
public sealed record SaveCategoryCommand(Guid Id, CategoryInput Input) : ICommand<Guid>;
public sealed record SaveTableCommand(Guid Id, TableInput Input) : ICommand<Guid>;
public sealed record SaveIngredientCommand(Guid Id, IngredientInput Input) : ICommand<Guid>;
public sealed record SaveDishCommand(Guid Id, DishInput Input) : ICommand<Guid>;
