namespace OnePortal.Tests.PhotoPrint.Unit.Application.UseCases.V1.Queries.Contact;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.PhotoPrint.Contact;
using OnePortal.Contract.Services.V1.PhotoPrint.Contact;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class PhotoPrintContactQueryHandlerTests
{
    [Fact]
    public Task GetContactConfigQueryPreservesStoreResult()
    {
        var request = new GetContactConfigQuery();
        return HandlerResultAssertions.PreservesAsync<IPhotoPrintStore, object>(
            token => target => target.GetContactConfigAsync(token),
            (target, token) => new GetContactConfigQueryHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }
}
