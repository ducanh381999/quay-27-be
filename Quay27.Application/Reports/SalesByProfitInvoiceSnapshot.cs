namespace Quay27.Application.Reports;

public sealed class SalesByProfitInvoiceSnapshot
{
    public Guid Id { get; init; }
    public string Code { get; init; } = string.Empty;
    public DateTime CreatedAtUtc { get; init; }
    public string? CustomerName { get; init; }
    public string? SellerDisplayName { get; init; }
    public decimal SubtotalAmount { get; init; }
    public decimal DiscountAmount { get; init; }
    /// <summary>Σ(line Quantity × Product.CostPrice) for this invoice.</summary>
    public decimal TotalCostAmount { get; init; }
}
