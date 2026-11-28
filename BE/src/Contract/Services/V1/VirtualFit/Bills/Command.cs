namespace OnePortal.Contract.Services.V1.VirtualFit.Bills;

using OnePortal.Contract.Abstractions.Message;

public sealed record IssueBillCommand(Guid OrderId) : ICommand<VfitBillView>;

public sealed record VoidBillCommand(Guid Id, VfitVoidBillInput Input) : ICommand<VfitBillView>;

public sealed record VfitVoidBillInput(string Reason, int ExpectedRevision);
