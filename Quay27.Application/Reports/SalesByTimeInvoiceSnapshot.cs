namespace Quay27.Application.Reports;

public sealed class SalesByTimeInvoiceSnapshot
{
    public Guid Id { get; init; }
    public string Code { get; init; } = string.Empty;
    public DateTime CreatedAtUtc { get; init; }
    public string? CustomerName { get; init; }
    public string? SellerDisplayName { get; init; }
    public decimal SubtotalAmount { get; init; }
    public decimal DiscountAmount { get; init; }
}

public sealed class SalesByTimeReturnSnapshot
{
    public DateTime CreatedAtUtc { get; init; }
    public decimal ReturnSubtotalAmount { get; init; }
}
