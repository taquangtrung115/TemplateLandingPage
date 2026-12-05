namespace OnePortal.Tests.PhotoPrint.Unit.Application.UseCases.V1.Commands.Payments;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.PhotoPrint.Payments;
using OnePortal.Contract.Services.V1.PhotoPrint.Payments;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class PhotoPrintPaymentsCommandHandlerTests
{
    [Fact]
    public Task ConfirmOfflinePhotoPaymentCommandPreservesStoreResult()
    {
        var request = new ConfirmOfflinePhotoPaymentCommand(
            OrderId: Guid.NewGuid(),
            Input: new ConfirmOfflinePhotoPaymentInput(1.25m, "staff note sample", 4));
        return HandlerResultAssertions.PreservesAsync<IPhotoPrintStore, object>(
            token => target => target.ConfirmOfflinePaymentAsync(request.OrderId, request.Input, token),
            (target, token) => new ConfirmOfflinePhotoPaymentCommandHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }

    [Fact]
    public Task ConfirmVietQrPaymentCommandPreservesStoreResult()
    {
        var request = new ConfirmVietQrPaymentCommand(
            Input: new ConfirmVietQrPaymentInput(
                OrderCode: "order code sample",
                CustomerPhone: "customer phone sample",
                BankCode: "MB",
                BankAccountNumber: "bank account number sample",
                Amount: 5.25m,
                TransferMemo: "transfer memo sample",
                Note: "note sample"));
        return HandlerResultAssertions.PreservesAsync<IPhotoPrintStore, object>(
            token => target => target.CreateVietQrPaymentAsync(request.Input, token),
            (target, token) => new ConfirmVietQrPaymentCommandHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }

    [Fact]
    public Task VerifyPhotoPaymentCommandPreservesStoreResult()
    {
        var request = new VerifyPhotoPaymentCommand(
            Id: Guid.NewGuid(),
            Input: new VerifyPhotoPaymentInput("Pending", "staff note sample", 4));
        return HandlerResultAssertions.PreservesAsync<IPhotoPrintStore, object>(
            token => target => target.VerifyPaymentAsync(request.Id, request.Input, token),
            (target, token) => new VerifyPhotoPaymentCommandHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }
}
