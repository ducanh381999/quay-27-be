using Quay27.Application.CustomerProfiles;

namespace Quay27.Application.Reports;

public static class CustomersByDebtGridBuilder
{
    public static string CustomerKey(string code, string name) =>
        CustomersBySaleGridBuilder.CustomerKey(code, name);

    public static IReadOnlyList<CustomersReportRowApiDto> Build(
        IReadOnlyList<CustomersByDebtMovementSnapshot> movements,
        DateTime fromUtc,
        DateTime toUtc)
    {
        var byCustomer = movements
            .GroupBy(x => CustomerKey(x.CustomerCode, x.CustomerName))
            .ToDictionary(g => g.Key, g => g.OrderBy(x => x.OccurredAtUtc).ThenBy(x => x.Code).ToList());

        var rows = new List<CustomersReportRowApiDto>();

        foreach (var key in byCustomer
            .Select(kv =>
            {
                var first = kv.Value[0];
                var opening = kv.Value
                    .Where(x => x.OccurredAtUtc < fromUtc)
                    .Sum(x => x.DebtImpact);
                var inPeriod = kv.Value
                    .Where(x => x.OccurredAtUtc >= fromUtc && x.OccurredAtUtc <= toUtc)
                    .ToList();
                var debit = inPeriod.Where(x => x.DebtImpact > 0m).Sum(x => x.DebtImpact);
                var credit = inPeriod.Where(x => x.DebtImpact < 0m).Sum(x => -x.DebtImpact);
                var closing = opening + debit - credit;
                return (
                    Key: kv.Key,
                    Code: first.CustomerCode,
                    Name: first.CustomerName,
                    Opening: opening,
                    Debit: debit,
                    Credit: credit,
                    Closing: closing,
                    Period: inPeriod);
            })
            .Where(x => x.Opening != 0m || x.Debit != 0m || x.Credit != 0m || x.Closing != 0m)
            .OrderByDescending(x => x.Closing)
            .ThenBy(x => x.Code))
        {
            rows.Add(new CustomersReportRowApiDto
            {
                RowKind = "group",
                CustomerCode = key.Code,
                CustomerName = key.Name,
                OpeningDebt = key.Opening,
                DebitAmount = key.Debit,
                CreditAmount = key.Credit,
                ClosingDebt = key.Closing,
            });

            foreach (var m in key.Period)
            {
                var debit = m.DebtImpact > 0m ? m.DebtImpact : 0m;
                var credit = m.DebtImpact < 0m ? -m.DebtImpact : 0m;
                rows.Add(new CustomersReportRowApiDto
                {
                    RowKind = "detail",
                    CustomerCode = key.Code,
                    CustomerName = key.Name,
                    Id = m.Id,
                    Code = m.Code,
                    OccurredAtUtc = m.OccurredAtUtc,
                    EntryType = EntryTypeLabel(m.SourceKind),
                    DebitAmount = debit,
                    CreditAmount = credit,
                });
            }
        }

        return rows;
    }

    private static string EntryTypeLabel(string sourceKind) => sourceKind switch
    {
        "invoice" => "Bán hàng",
        "return" => "Trả hàng",
        CustomerReceivableTransactionKinds.Payment => "Thanh toán",
        CustomerReceivableTransactionKinds.PaymentDiscount => "Chiết khấu",
        CustomerReceivableTransactionKinds.QrPayment => "Thanh toán QR",
        CustomerReceivableTransactionKinds.Adjustment => "Điều chỉnh",
        _ => sourceKind,
    };
}
