namespace OnePortal.Tests.PhotoPrint.Unit.Application.UseCases.V1.Queries.Orders;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.PhotoPrint.Orders;
using OnePortal.Contract.Services.V1.PhotoPrint;
using OnePortal.Contract.Services.V1.PhotoPrint.Orders;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class PhotoPrintOrdersQueryHandlerTests
{
    [Fact]
    public Task GetOrderStatusQueryPreservesStoreResult()
    {
        var request = new GetOrderStatusQuery("TEST-001", "0912345678");
        return HandlerResultAssertions.PreservesAsync<IPhotoPrintStore, object>(
            token => target => target.GetOrderStatusAsync(request.Code, request.Phone, token),
            (target, token) => new GetOrderStatusQueryHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }

    [Fact]
    public Task GetOrdersQueryPreservesStoreResult()
    {
        var request = new GetOrdersQuery(new PhotoQueueFilter("sample", "Pending", "priority sample", 5, 20, "quality sample"));
        return HandlerResultAssertions.PreservesAsync<IPhotoPrintStore, object>(
            token => target => target.GetOrdersAsync(request.Filter, token),
            (target, token) => new GetOrdersQueryHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }
}
