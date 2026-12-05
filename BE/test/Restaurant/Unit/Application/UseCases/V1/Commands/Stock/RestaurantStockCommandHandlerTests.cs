namespace OnePortal.Tests.Restaurant.Unit.Application.UseCases.V1.Commands.Stock;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.Restaurant.Stock;
using OnePortal.Contract.Services.V1.Restaurant.Stock;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class RestaurantStockCommandHandlerTests
{
    [Fact]
    public Task PostSaleCommandPreservesStoreResult()
    {
        var request = new PostSaleCommand(new PostSaleInput(Guid.NewGuid(), Guid.NewGuid(), "note sample", null));
        return HandlerResultAssertions.PreservesAsync<IRestaurantStore, Guid>(
            token => target => target.PostSaleAsync(request.Input, token),
            (target, token) => new PostSaleCommandHandler(target).Handle(request, token),
            Guid.NewGuid());
    }

    [Fact]
    public Task PostStockCommandPreservesStoreResult()
    {
        var request = new PostStockCommand(
            Input: new PostStockInput(Guid.NewGuid(), "Leave", "reference sample", "note sample", null));
        return HandlerResultAssertions.PreservesAsync<IRestaurantStore, Guid>(
            token => target => target.PostStockAsync(request.Input, token),
            (target, token) => new PostStockCommandHandler(target).Handle(request, token),
            Guid.NewGuid());
    }

    [Fact]
    public Task ReverseSaleCommandPreservesStoreResult()
    {
        var request = new ReverseSaleCommand(Guid.NewGuid(), new ReverseSaleInput(Guid.NewGuid(), "note sample"));
        return HandlerResultAssertions.PreservesAsync<IRestaurantStore, Guid>(
            token => target => target.ReverseSaleAsync(request.Id, request.Input, token),
            (target, token) => new ReverseSaleCommandHandler(target).Handle(request, token),
            Guid.NewGuid());
    }
}
