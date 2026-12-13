namespace Quay27.Application.Reports;

public sealed class CustomersByGoodsSaleLineSnapshot
{
    public Guid InvoiceId { get; init; }
    public string InvoiceCode { get; init; } = string.Empty;
    public DateTime InvoiceCreatedAtUtc { get; init; }
    public string CustomerCode { get; init; } = string.Empty;
    public string CustomerName { get; init; } = string.Empty;
    public Guid ProductId { get; init; }
    public string ProductCode { get; init; } = string.Empty;
    public string ProductName { get; init; } = string.Empty;
    public int Quantity { get; init; }
    public decimal LineTotal { get; init; }
}

public sealed class CustomersByGoodsReturnLineSnapshot
{
    public string CustomerCode { get; init; } = string.Empty;
    public string CustomerName { get; init; } = string.Empty;
    public Guid ProductId { get; init; }
    public string ProductCode { get; init; } = string.Empty;
    public string ProductName { get; init; } = string.Empty;
    public int Quantity { get; init; }
    public decimal LineTotal { get; init; }
}
