namespace OnePortal.Application.Abstractions;

using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit;
using OnePortal.Contract.Services.V1.VirtualFit.Catalog;
using OnePortal.Contract.Services.V1.VirtualFit.Inventory;
using OnePortal.Contract.Services.V1.VirtualFit.Orders;
using OnePortal.Contract.Services.V1.VirtualFit.Bills;
using OnePortal.Contract.Services.V1.VirtualFit.Payments;

public interface IVirtualFitStore
{
    Task<Result<VfitCategoryView>> SaveCategoryAsync(Guid? id, VfitCategoryInput input, CancellationToken cancellationToken);
    Task<Result<bool>> DeleteCategoryAsync(Guid id, CancellationToken cancellationToken);
    Task<Result<VfitProductView>> SaveProductAsync(Guid? id, VfitProductInput input, CancellationToken cancellationToken);
    Task<Result<bool>> DeleteProductAsync(Guid id, CancellationToken cancellationToken);
    Task<Result<VfitProductView>> SaveSkusAsync(Guid id, VfitSkusInput input, CancellationToken cancellationToken);
    Task<Result<VfitImageView>> UploadProductImageAsync(Guid productId, Stream content, long length, CancellationToken cancellationToken);
    Task<Result<VfitImageFile>> GetProductImageAsync(Guid id, CancellationToken cancellationToken);
    Task<Result<IReadOnlyList<VfitProductImageView>>> ListProductImagesAsync(Guid productId, CancellationToken cancellationToken);
    Task<Result<bool>> DeleteProductImageAsync(Guid productId, Guid imageId, CancellationToken cancellationToken);
    Task<Result<IReadOnlyList<VfitCategoryView>>> GetCategoriesAsync(bool includeInactive, CancellationToken cancellationToken);
    Task<Result<VfitPage<VfitProductView>>> GetProductsAsync(VfitProductFilter filter, CancellationToken cancellationToken);
    Task<Result<VfitProductView>> GetProductAsync(string slug, CancellationToken cancellationToken);
    Task<Result<VfitInventorySkuView>> AdjustInventoryAsync(VfitAdjustmentInput input, CancellationToken cancellationToken);
    Task<Result<VfitReceiptView>> CreateReceiptAsync(VfitReceiptInput input, CancellationToken cancellationToken);
    Task<Result<VfitReceiptView>> SetReceiptStatusAsync(Guid id, VfitReceiptStatusInput input, bool complete, CancellationToken cancellationToken);
    Task<Result<VfitPage<VfitInventorySkuView>>> GetInventoryAsync(VfitInventoryFilter filter, CancellationToken cancellationToken);
    Task<Result<VfitPage<VfitLedgerView>>> GetLedgerAsync(VfitLedgerFilter filter, CancellationToken cancellationToken);
    Task<Result<VfitPage<VfitReceiptView>>> GetReceiptsAsync(VfitQueueFilter filter, CancellationToken cancellationToken);
    Task<Result<VfitOrderView>> CreateOrderAsync(VfitOrderInput input, CancellationToken cancellationToken);
    Task<Result<VfitOrderView>> ExpireHoldAsync(Guid id, int revision, CancellationToken cancellationToken);
    Task<Result<VfitOrderView>> SetOrderStatusAsync(Guid id, VfitOrderStatusInput input, CancellationToken cancellationToken);
    Task<Result<VfitOrderView>> TrackOrderAsync(string orderCode, string phone, CancellationToken cancellationToken);
    Task<Result<VfitPage<VfitOrderView>>> GetOrdersAsync(VfitOrderFilter filter, CancellationToken cancellationToken);
    Task<Result<VfitOrderView>> GetOrderAsync(Guid id, CancellationToken cancellationToken);
    Task<Result<VfitDashboardView>> GetDashboardAsync(CancellationToken cancellationToken);
    Task<Result<IReadOnlyList<VfitCartSkuView>>> ValidateCartAsync(IReadOnlyList<VfitOrderLineInput> items, CancellationToken cancellationToken);
    Task<Result<VfitBillView>> IssueBillAsync(Guid orderId, CancellationToken cancellationToken);
    Task<Result<VfitBillView>> VoidBillAsync(Guid id, VfitVoidBillInput input, CancellationToken cancellationToken);
    Task<Result<VfitBillView>> TrackBillAsync(string? billNumber, string? orderCode, string phone, CancellationToken cancellationToken);
    Task<Result<VfitPage<VfitBillView>>> GetBillsAsync(VfitQueueFilter filter, CancellationToken cancellationToken);
    Task<Result<VfitBillView>> GetBillAsync(Guid id, CancellationToken cancellationToken);
    Task<Result<VfitPaymentConfigView>> SavePaymentConfigAsync(VfitPaymentConfigInput input, CancellationToken cancellationToken);
    Task<Result<VfitPaymentSubmissionView>> ConfirmMomoAsync(VfitMomoConfirmInput input, CancellationToken cancellationToken);
    Task<Result<VfitPaymentSubmissionView>> ConfirmBankAsync(VfitBankConfirmInput input, CancellationToken cancellationToken);
    Task<Result<VfitPaymentView>> VerifyPaymentAsync(Guid id, VfitVerifyPaymentInput input, CancellationToken cancellationToken);
    Task<Result<VfitPaymentConfigView>> GetPaymentConfigAsync(CancellationToken cancellationToken);
    Task<Result<VfitPage<VfitPaymentView>>> GetPaymentsAsync(VfitPaymentFilter filter, CancellationToken cancellationToken);
}
