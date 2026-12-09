namespace Quay27.Application.Reports;

public sealed class CustomersBySaleInvoiceSnapshot
{
    public Guid Id { get; init; }
    public string Code { get; init; } = string.Empty;
    public DateTime CreatedAtUtc { get; init; }
    public string CustomerCode { get; init; } = string.Empty;
    public string CustomerName { get; init; } = string.Empty;
    public string? SellerDisplayName { get; init; }
    public int Quantity { get; init; }
    public decimal SubtotalAmount { get; init; }
    public decimal DiscountAmount { get; init; }
}

public sealed class CustomersBySaleReturnSnapshot
{
    public string CustomerCode { get; init; } = string.Empty;
    public string CustomerName { get; init; } = string.Empty;
    public decimal ReturnSubtotalAmount { get; init; }
}
