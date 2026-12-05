namespace OnePortal.Tests.PhotoPrint.Unit.Application.UseCases.V1.Commands.Contact;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.PhotoPrint.Contact;
using OnePortal.Contract.Services.V1.PhotoPrint.Contact;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class PhotoPrintContactCommandHandlerTests
{
    [Fact]
    public Task SaveContactConfigCommandPreservesStoreResult()
    {
        var request = new SaveContactConfigCommand(
            Input: new PhotoContactInput(
                BrandName: "brand name sample",
                Hotline: "hotline sample",
                Email: "guest@example.test",
                Address: "address sample",
                WorkingHours: "working hours sample",
                MessengerEnabled: true,
                MessengerPageIdOrUsername: "messenger page id or username sample",
                MessengerLinkOverride: "messenger link override sample",
                MessengerPrefillText: "messenger prefill text sample",
                MessengerQrImageUrl: "messenger qr image url sample",
                FbCustomerChatEnabled: true,
                FbAppId: "fb app id sample",
                ZaloEnabled: true,
                ZaloAccountName: "zalo account name sample",
                ZaloPhoneOrOaId: "zalo phone or oa id sample",
                ZaloLinkOverride: "zalo link override sample",
                ZaloPrefillText: "zalo prefill text sample",
                ZaloQrImageUrl: "zalo qr image url sample",
                VietQrEnabled: true,
                BankCode: "MB",
                BankAccountNumber: "bank account number sample",
                BankAccountName: "bank account name sample",
                BankBranch: "bank branch sample"));
        return HandlerResultAssertions.PreservesAsync<IPhotoPrintStore, object>(
            token => target => target.SaveContactConfigAsync(request.Input, token),
            (target, token) => new SaveContactConfigCommandHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }
}
