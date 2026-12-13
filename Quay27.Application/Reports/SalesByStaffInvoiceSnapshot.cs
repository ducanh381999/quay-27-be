namespace Quay27.Application.Reports;

public sealed class SalesByStaffInvoiceSnapshot
{
    public Guid Id { get; init; }
    public string Code { get; init; } = string.Empty;
    public DateTime CreatedAtUtc { get; init; }
    public string? CustomerName { get; init; }
    public Guid? SellerUserId { get; init; }
    public string SellerDisplayName { get; init; } = string.Empty;
    public decimal SubtotalAmount { get; init; }
}

public sealed class SalesByStaffReturnSnapshot
{
    public DateTime CreatedAtUtc { get; init; }
    public Guid? SellerUserId { get; init; }
    public string SellerDisplayName { get; init; } = string.Empty;
    public decimal ReturnSubtotalAmount { get; init; }
}
