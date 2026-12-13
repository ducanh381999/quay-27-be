namespace Quay27.Application.Reports;

public sealed class EndOfDayReportRowApiDto
{
    public string Code { get; init; } = string.Empty;
    public DateTime CreatedAtUtc { get; init; }
    public string? CustomerName { get; init; }
    public string? SellerDisplayName { get; init; }
    public int Quantity { get; init; }
    public decimal SubtotalAmount { get; init; }
    public decimal DiscountAmount { get; init; }
    public decimal OtherRevenue { get; init; }
    public decimal Vat { get; init; }
    public decimal Rounding { get; init; }
    public decimal ReturnFee { get; init; }
    public decimal PaidAmount { get; init; }
}

/// <summary>Unified grid row for all end-of-day concerns (only relevant fields are set).</summary>
public sealed class EndOfDayUnifiedRowApiDto
{
    /// <summary>"group" | "detail". Defaults to detail for non-sales concerns.</summary>
    public string? RowKind { get; init; }
    public string? GroupKey { get; init; }
    public Guid? Id { get; init; }
    public string? Label { get; init; }
    public string? Code { get; init; }
    public DateTime? OccurredAtUtc { get; init; }
    public string? CustomerName { get; init; }
    public string? SellerDisplayName { get; init; }
    public string? CategoryName { get; init; }
    public string? CounterpartyName { get; init; }
    public string? EntryType { get; init; }
    public string? ProductCode { get; init; }
    public string? ProductName { get; init; }
    public int? Quantity { get; init; }
    public int? ReturnQuantity { get; init; }
    public decimal? SubtotalAmount { get; init; }
    public decimal? DiscountAmount { get; init; }
    public decimal? OtherRevenue { get; init; }
    public decimal? Vat { get; init; }
    public decimal? Rounding { get; init; }
    public decimal? ReturnFee { get; init; }
    public decimal? PaidAmount { get; init; }
    public decimal? Amount { get; init; }
    public decimal? CashAmount { get; init; }
    public decimal? TransferAmount { get; init; }
    public decimal? CardAmount { get; init; }
    public decimal? ReturnValue { get; init; }
    public decimal? NetRevenue { get; init; }
    public decimal? ListPrice { get; init; }
    public decimal? Variance { get; init; }
    public int? TransactionCount { get; init; }
    public string? SourceCode { get; init; }
    public decimal? Value { get; init; }
}

public sealed class SalesReportRowApiDto
{
    /// <summary>"group" (day) | "detail" (invoice).</summary>
    public string? RowKind { get; init; }
    public string TimeLabel { get; init; } = string.Empty;
    public string? BucketDate { get; init; }
    public Guid? Id { get; init; }
    public string? Code { get; init; }
    public DateTime? OccurredAtUtc { get; init; }
    public string? CustomerName { get; init; }
    public string? SellerDisplayName { get; init; }
    /// <summary>Seller key for concern=staff. Guid.Empty when invoice/return has no seller.</summary>
    public Guid? SellerUserId { get; init; }
    public int? InvoiceCount { get; init; }
    public int? ReturnCount { get; init; }
    public decimal? GoodsAmount { get; init; }
    public decimal? DiscountAmount { get; init; }
    public decimal Revenue { get; init; }
    public decimal ReturnValue { get; init; }
    public decimal NetRevenue { get; init; }
    /// <summary>Σ(Quantity × Product.CostPrice). Used by concern=profit.</summary>
    public decimal? TotalCostAmount { get; init; }
    /// <summary>Revenue − TotalCostAmount. Used by concern=profit.</summary>
    public decimal? GrossProfit { get; init; }
}

public sealed class OrdersReportRowApiDto
{
    public string Code { get; init; } = string.Empty;
    public DateTime CreatedAtUtc { get; init; }
    public string? CustomerName { get; init; }
    public string Status { get; init; } = string.Empty;
    public decimal AmountDue { get; init; }
    public decimal AmountPaid { get; init; }
}

public sealed class ProductsReportRowApiDto
{
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public int QtySold { get; init; }
    public int QtyReturned { get; init; }
    public decimal Revenue { get; init; }
    public decimal ReturnValue { get; init; }
    public decimal NetRevenue { get; init; }
}

public sealed class CustomersReportRowApiDto
{
    /// <summary>"group" (customer) | "detail" (invoice/ledger movement).</summary>
    public string? RowKind { get; init; }
    public string CustomerCode { get; init; } = string.Empty;
    public string CustomerName { get; init; } = string.Empty;
    public Guid? Id { get; init; }
    public string? Code { get; init; }
    public DateTime? OccurredAtUtc { get; init; }
    public string? SellerDisplayName { get; init; }
    /// <summary>Detail movement kind label (e.g. Bán hàng, Thanh toán). Used by concern=debt.</summary>
    public string? EntryType { get; init; }
    public int? Quantity { get; init; }
    /// <summary>SL mua. Used by concern=goodsByCustomer.</summary>
    public int? QtySold { get; init; }
    /// <summary>SL trả. Used by concern=goodsByCustomer.</summary>
    public int? QtyReturned { get; init; }
    /// <summary>Tên hàng on product detail rows. Used by concern=goodsByCustomer.</summary>
    public string? ProductName { get; init; }
    public int? InvoiceCount { get; init; }
    public int? ReturnCount { get; init; }
    public decimal? GoodsAmount { get; init; }
    public decimal? DiscountAmount { get; init; }
    public decimal Revenue { get; init; }
    public decimal ReturnValue { get; init; }
    public decimal NetRevenue { get; init; }
    /// <summary>Σ(Quantity × Product.CostPrice). Used by concern=profit.</summary>
    public decimal? TotalCostAmount { get; init; }
    /// <summary>NetRevenue − TotalCostAmount (group) or Revenue − TotalCostAmount (detail).</summary>
    public decimal? GrossProfit { get; init; }
    /// <summary>Nợ đầu kỳ. Used by concern=debt.</summary>
    public decimal? OpeningDebt { get; init; }
    /// <summary>Ghi nợ in period. Used by concern=debt.</summary>
    public decimal? DebitAmount { get; init; }
    /// <summary>Ghi có in period. Used by concern=debt.</summary>
    public decimal? CreditAmount { get; init; }
    /// <summary>Nợ cuối kỳ. Used by concern=debt.</summary>
    public decimal? ClosingDebt { get; init; }
}

public sealed class SuppliersReportRowApiDto
{
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public decimal PurchaseValue { get; init; }
    public decimal ReturnValue { get; init; }
    public decimal NetValue { get; init; }
}
