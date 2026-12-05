namespace OnePortal.Tests.PhotoPrint.Unit.Application.UseCases.V1.Queries.Payments;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.PhotoPrint.Payments;
using OnePortal.Contract.Services.V1.PhotoPrint.Payments;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class PhotoPrintPaymentsQueryHandlerTests
{
    [Fact]
    public Task GetPhotoPaymentsQueryPreservesStoreResult()
    {
        var request = new GetPhotoPaymentsQuery(new PhotoPaymentFilter("sample", "Pending", 4, 20));
        return HandlerResultAssertions.PreservesAsync<IPhotoPrintStore, object>(
            token => target => target.GetPaymentsAsync(request.Filter, token),
            (target, token) => new GetPhotoPaymentsQueryHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }
}
