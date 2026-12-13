namespace Quay27.Application.Reports;

public sealed class SalesByReturnsReturnSnapshot
{
    public Guid Id { get; init; }
    public string Code { get; init; } = string.Empty;
    public DateTime CreatedAtUtc { get; init; }
    public string? CustomerName { get; init; }
    public decimal ReturnSubtotalAmount { get; init; }
}
