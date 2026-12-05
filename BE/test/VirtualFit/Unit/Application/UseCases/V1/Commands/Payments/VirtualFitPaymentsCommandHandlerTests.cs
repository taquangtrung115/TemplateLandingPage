namespace OnePortal.Tests.VirtualFit.Unit.Application.UseCases.V1.Commands.Payments;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.VirtualFit.Payments;
using OnePortal.Contract.Services.V1.VirtualFit.Payments;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class VirtualFitPaymentsCommandHandlerTests
{
    [Fact]
    public Task ConfirmBankCommandPreservesStoreResult()
    {
        var request = new ConfirmBankCommand(
            Input: new VfitBankConfirmInput(
                OrderCode: "order code sample",
                BankCode: "MB",
                Amount: 3.25m,
                TransferMemo: "transfer memo sample",
                CustomerPhone: "customer phone sample",
                Note: "note sample",
                ExpectedConfigRevision: 8));
        return HandlerResultAssertions.PreservesAsync<IVirtualFitStore, VfitPaymentSubmissionView>(
            token => target => target.ConfirmBankAsync(request.Input, token),
            (target, token) => new ConfirmBankCommandHandler(target).Handle(request, token),
            new VfitPaymentSubmissionView(
                TransactionCode: "transaction code sample",
                Status: "Pending",
                PaymentStatus: "payment status sample",
                BillNumber: "bill number sample"));
    }

    [Fact]
    public Task ConfirmMomoCommandPreservesStoreResult()
    {
        var request = new ConfirmMomoCommand(
            Input: new VfitMomoConfirmInput(
                OrderCode: "order code sample",
                Amount: 2.25m,
                MomoTransId: "momo trans id sample",
                CustomerPhone: "customer phone sample",
                Note: "note sample",
                ExpectedConfigRevision: 7));
        return HandlerResultAssertions.PreservesAsync<IVirtualFitStore, VfitPaymentSubmissionView>(
            token => target => target.ConfirmMomoAsync(request.Input, token),
            (target, token) => new ConfirmMomoCommandHandler(target).Handle(request, token),
            new VfitPaymentSubmissionView(
                TransactionCode: "transaction code sample",
                Status: "Pending",
                PaymentStatus: "payment status sample",
                BillNumber: "bill number sample"));
    }

    [Fact]
    public Task SavePaymentConfigCommandPreservesStoreResult()
    {
        var request = new SavePaymentConfigCommand(
            Input: new VfitPaymentConfigInput(
                StoreName: "store name sample",
                Hotline: "hotline sample",
                Address: "address sample",
                MomoEnabled: true,
                MomoPartnerName: "momo partner name sample",
                MomoPhone: "momo phone sample",
                MomoQrImageUrl: "momo qr image url sample",
                MomoPayLinkTemplate: "momo pay link template sample",
                BankEnabled: true,
                BankCode: "MB",
                BankName: "bank name sample",
                BankAccountNumber: "bank account number sample",
                BankAccountName: "bank account name sample",
                BankBranch: "bank branch sample",
                ExpectedRevision: 16));
        return HandlerResultAssertions.PreservesAsync<IVirtualFitStore, VfitPaymentConfigView>(
            token => target => target.SavePaymentConfigAsync(request.Input, token),
            (target, token) => new SavePaymentConfigCommandHandler(target).Handle(request, token),
            new VfitPaymentConfigView(
                StoreName: "store name sample",
                Hotline: "hotline sample",
                Address: "address sample",
                MomoEnabled: true,
                MomoPartnerName: "momo partner name sample",
                MomoPhone: "momo phone sample",
                MomoQrImageUrl: "momo qr image url sample",
                MomoPayLinkTemplate: "momo pay link template sample",
                BankEnabled: true,
                BankCode: "MB",
                BankName: "bank name sample",
                BankAccountNumber: "bank account number sample",
                BankAccountName: "bank account name sample",
                BankBranch: "bank branch sample",
                IsDemo: true,
                Revision: 17));
    }

    [Fact]
    public Task VerifyPaymentCommandPreservesStoreResult()
    {
        var request = new VerifyPaymentCommand(
            Id: Guid.NewGuid(),
            Input: new VfitVerifyPaymentInput(true, "provider trans id sample", "staff note sample", 5));
        return HandlerResultAssertions.PreservesAsync<IVirtualFitStore, VfitPaymentView>(
            token => target => target.VerifyPaymentAsync(request.Id, request.Input, token),
            (target, token) => new VerifyPaymentCommandHandler(target).Handle(request, token),
            new VfitPaymentView(
                Id: Guid.NewGuid(),
                TransactionCode: "transaction code sample",
                OrderId: Guid.NewGuid(),
                OrderCode: "order code sample",
                BillId: Guid.NewGuid(),
                Channel: "channel sample",
                ProviderName: "provider name sample",
                DestinationAccount: "destination account sample",
                Amount: 9.25m,
                TransferMemo: "transfer memo sample",
                ProviderTransId: "provider trans id sample",
                CustomerPhone: "customer phone sample",
                Note: "note sample",
                Status: "Pending",
                StaffNote: "staff note sample",
                VerifiedByUserId: Guid.NewGuid(),
                CreatedAtUtc: new DateTime(2027, 1, 21, 8, 0, 0, DateTimeKind.Utc),
                VerifiedAtUtc: new DateTime(2027, 1, 22, 8, 0, 0, DateTimeKind.Utc),
                Revision: 20));
    }
}
