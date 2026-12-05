namespace OnePortal.Tests.VirtualFit.Unit.Application.UseCases.V1.Queries.Payments;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.VirtualFit.Payments;
using OnePortal.Contract.Services.V1.VirtualFit;
using OnePortal.Contract.Services.V1.VirtualFit.Payments;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class VirtualFitPaymentsQueryHandlerTests
{
    [Fact]
    public Task GetPaymentConfigQueryPreservesStoreResult()
    {
        var request = new GetPaymentConfigQuery();
        return HandlerResultAssertions.PreservesAsync<IVirtualFitStore, VfitPaymentConfigView>(
            token => target => target.GetPaymentConfigAsync(token),
            (target, token) => new GetPaymentConfigQueryHandler(target).Handle(request, token),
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
    public Task GetPaymentsQueryPreservesStoreResult()
    {
        var request = new GetPaymentsQuery(new VfitPaymentFilter("sample", "Pending", "channel sample", 5, 20));
        return HandlerResultAssertions.PreservesAsync<IVirtualFitStore, VfitPage<VfitPaymentView>>(
            token => target => target.GetPaymentsAsync(request.Filter, token),
            (target, token) => new GetPaymentsQueryHandler(target).Handle(request, token),
            new VfitPage<VfitPaymentView>([], 3, 4, 20));
    }
}
