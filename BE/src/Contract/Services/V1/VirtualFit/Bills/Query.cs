namespace OnePortal.Contract.Services.V1.VirtualFit.Bills;

using OnePortal.Contract.Abstractions.Message;

public sealed record TrackBillQuery(string? BillNumber, string? OrderCode, string Phone) : IQuery<VfitBillView>;

public sealed record GetBillsQuery(VfitQueueFilter Filter) : IQuery<VfitPage<VfitBillView>>;

public sealed record GetBillQuery(Guid Id) : IQuery<VfitBillView>;
