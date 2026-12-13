namespace Quay27.Application.Reports;

/// <summary>
/// Builds REA-style group + detail rows for EOD sales (vertical display).
/// Adjustment columns (other/VAT/rounding/return fee) are 0 until domain fields exist.
/// </summary>
public static class EndOfDaySalesGridBuilder
{
    public const string InvoicesGroupKey = "invoices";

    public static IReadOnlyList<EndOfDayUnifiedRowApiDto> Build(
        IReadOnlyList<EndOfDaySalesRowDto> sales,
        bool vertical)
    {
        if (!vertical)
        {
            return sales.Select(MapDetailRow).ToList();
        }

        if (sales.Count == 0)
            return Array.Empty<EndOfDayUnifiedRowApiDto>();

        var details = sales.Select(MapDetailRow).ToList();
        var group = new EndOfDayUnifiedRowApiDto
        {
            RowKind = "group",
            GroupKey = InvoicesGroupKey,
            Label = $"Hóa đơn: {sales.Count}",
            Code = $"Hóa đơn: {sales.Count}",
            Quantity = sales.Sum(x => x.Quantity),
            SubtotalAmount = sales.Sum(x => x.SubtotalAmount),
            DiscountAmount = sales.Sum(x => x.DiscountAmount),
            OtherRevenue = 0m,
            Vat = 0m,
            Rounding = 0m,
            ReturnFee = 0m,
            PaidAmount = sales.Sum(x => x.PaidAmount),
            TransactionCount = sales.Count,
        };

        var rows = new List<EndOfDayUnifiedRowApiDto>(1 + details.Count) { group };
        rows.AddRange(details);
        return rows;
    }

    private static EndOfDayUnifiedRowApiDto MapDetailRow(EndOfDaySalesRowDto row) =>
        new()
        {
            RowKind = "detail",
            GroupKey = InvoicesGroupKey,
            Id = row.Id,
            Code = row.Code,
            OccurredAtUtc = row.CreatedAtUtc,
            CustomerName = row.CustomerName,
            SellerDisplayName = row.SellerDisplayName,
            Quantity = row.Quantity,
            SubtotalAmount = row.SubtotalAmount,
            DiscountAmount = row.DiscountAmount,
            OtherRevenue = 0m,
            Vat = 0m,
            Rounding = 0m,
            ReturnFee = 0m,
            PaidAmount = row.PaidAmount,
        };
}
