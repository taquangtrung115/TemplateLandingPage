namespace OnePortal.Tests.PhotoPrint.Unit.Application.UseCases.V1.Commands.Support;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.PhotoPrint.Support;
using OnePortal.Contract.Services.V1.PhotoPrint;
using OnePortal.Contract.Services.V1.PhotoPrint.Support;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class PhotoPrintSupportCommandHandlerTests
{
    [Fact]
    public Task CreateSupportRequestCommandPreservesStoreResult()
    {
        var request = new CreateSupportRequestCommand(
            Input: new PhotoSupportInput(
                FullName: "full name sample",
                Phone: "0912345678",
                Email: "guest@example.test",
                Topic: "topic sample",
                Priority: "priority sample",
                OrderCode: "order code sample",
                AttachmentUrl: "attachment url sample",
                Message: "message sample"));
        return HandlerResultAssertions.PreservesAsync<IPhotoPrintStore, object>(
            token => target => target.CreateSupportRequestAsync(request.Input, token),
            (target, token) => new CreateSupportRequestCommandHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }

    [Fact]
    public Task SetSupportStatusCommandPreservesStoreResult()
    {
        var request = new SetSupportStatusCommand(Guid.NewGuid(), new PhotoStatusInput("Pending", 3, "admin note sample"));
        return HandlerResultAssertions.PreservesAsync<IPhotoPrintStore, object>(
            token => target => target.SetSupportStatusAsync(request.Id, request.Input, token),
            (target, token) => new SetSupportStatusCommandHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }
}
