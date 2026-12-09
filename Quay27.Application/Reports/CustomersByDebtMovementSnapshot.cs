namespace Quay27.Application.Reports;

public sealed class CustomersByDebtMovementSnapshot
{
    public Guid? Id { get; init; }
    public string? Code { get; init; }
    public DateTime OccurredAtUtc { get; init; }
    public string CustomerCode { get; init; } = string.Empty;
    public string CustomerName { get; init; } = string.Empty;
    /// <summary>invoice | return | payment | payment_discount | qr_payment | adjustment</summary>
    public string SourceKind { get; init; } = string.Empty;
    /// <summary>Positive = ghi nợ (increase AR); negative = ghi có (decrease AR).</summary>
    public decimal DebtImpact { get; init; }
}
