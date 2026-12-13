namespace OnePortal.Application.Abstractions;

using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Reelmark.Catalog;
using OnePortal.Contract.Services.V1.Reelmark.Content;
using OnePortal.Contract.Services.V1.Reelmark.Inquiries;

public interface IReelmarkStore
{
    Task<Result<InquiryReceipt>> CreateInquiryAsync(CreateInquiryCommand command, CancellationToken cancellationToken);
    Task<Result<InquiryPage>> GetInquiriesAsync(int page, CancellationToken cancellationToken, string? status = null);
    Task<Result<InquiryReceipt>> SetInquiryStatusAsync(SetInquiryStatusCommand request, CancellationToken ct);
    Task<Result<ReelmarkProductPage>> GetProductsAsync(int page, CancellationToken cancellationToken);
    Task<Result<ReelmarkContentView>> GetContentAsync(bool admin, CancellationToken cancellationToken);
    Task<Result<ReelmarkContentView>> SaveContentAsync(SaveReelmarkContentCommand request, CancellationToken cancellationToken);
}
