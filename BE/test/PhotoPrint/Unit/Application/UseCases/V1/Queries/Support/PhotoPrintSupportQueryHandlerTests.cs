namespace OnePortal.Tests.PhotoPrint.Unit.Application.UseCases.V1.Queries.Support;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.PhotoPrint.Support;
using OnePortal.Contract.Services.V1.PhotoPrint;
using OnePortal.Contract.Services.V1.PhotoPrint.Support;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class PhotoPrintSupportQueryHandlerTests
{
    [Fact]
    public Task GetSupportRequestsQueryPreservesStoreResult()
    {
        var request = new GetSupportRequestsQuery(
            Filter: new PhotoQueueFilter("sample", "Pending", "priority sample", 5, 20, "quality sample"));
        return HandlerResultAssertions.PreservesAsync<IPhotoPrintStore, object>(
            token => target => target.GetSupportRequestsAsync(request.Filter, token),
            (target, token) => new GetSupportRequestsQueryHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }

    [Fact]
    public Task GetSupportStatusQueryPreservesStoreResult()
    {
        var request = new GetSupportStatusQuery("TEST-001", "guest@example.test");
        return HandlerResultAssertions.PreservesAsync<IPhotoPrintStore, object>(
            token => target => target.GetSupportStatusAsync(request.Code, request.Contact, token),
            (target, token) => new GetSupportStatusQueryHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }
}
