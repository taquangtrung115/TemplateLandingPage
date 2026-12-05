namespace OnePortal.Tests.PhotoPrint.Unit.Application.UseCases.V1.Queries.Demos;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.PhotoPrint.Demos;
using OnePortal.Contract.Services.V1.PhotoPrint.Demos;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class PhotoPrintDemosQueryHandlerTests
{
    [Fact]
    public Task GetDemosQueryPreservesStoreResult()
    {
        var request = new GetDemosQuery("model3dtype sample", "sample", true, 5, 20);
        return HandlerResultAssertions.PreservesAsync<IPhotoPrintStore, object>(
            token => target => target.GetDemosAsync(request.Model3DType, request.Search, request.IncludeInactive, request.Page, request.PageSize, token),
            (target, token) => new GetDemosQueryHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }
}
