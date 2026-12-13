namespace OnePortal.Application.UseCases.V1.Queries.Reelmark.Inquiries;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Reelmark.Inquiries;

public sealed class GetInquiriesQueryHandler(IReelmarkStore store) : IQueryHandler<GetInquiriesQuery, InquiryPage>
{
    private readonly IReelmarkStore _store = store;

    public Task<Result<InquiryPage>> Handle(GetInquiriesQuery request, CancellationToken cancellationToken) =>
        _store.GetInquiriesAsync(request.Page, cancellationToken, request.Status);
}
