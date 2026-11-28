namespace OnePortal.Application.UseCases.V1.Queries.VirtualFit.Bills;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Bills;

public sealed class TrackBillQueryHandler(IVirtualFitStore store) : IQueryHandler<TrackBillQuery, VfitBillView>
{
    public Task<Result<VfitBillView>> Handle(TrackBillQuery request, CancellationToken cancellationToken) =>
        store.TrackBillAsync(request.BillNumber, request.OrderCode, request.Phone, cancellationToken);
}
