namespace OnePortal.Domain.Entities.Restaurant;

using OnePortal.Domain.Abstractions;

public sealed class StockDocument : TenantEntity<Guid>
{
    public StockDocument() => Id = Guid.NewGuid();

    public Guid RequestId { get; set; }
    public string RequestHash { get; set; } = "";
    public StockDocumentKind Kind { get; set; }
    public string Reference { get; set; } = "";
    public string Note { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
    public Guid? CreatedByUserId { get; set; }
    public Guid? DiningTableId { get; set; }
    public Guid? ReversesId { get; set; }
    public long Total { get; set; }
}
