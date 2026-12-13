using System.Globalization;
using Quay27.Application.Common;

namespace Quay27.Application.Reports;

public static class SalesByTimeGridBuilder
{
    public static IReadOnlyList<SalesReportRowApiDto> Build(
        IReadOnlyList<SalesByTimeInvoiceSnapshot> invoices,
        IReadOnlyList<SalesByTimeReturnSnapshot> returns)
    {
        var invoicesByDay = invoices
            .GroupBy(x => VietnamDate.ToVietnamDate(x.CreatedAtUtc))
            .ToDictionary(g => g.Key, g => g.OrderBy(x => x.CreatedAtUtc).ToList());

        var returnsByDay = returns
            .GroupBy(x => VietnamDate.ToVietnamDate(x.CreatedAtUtc))
            .ToDictionary(g => g.Key, g => g.ToList());

        var days = invoicesByDay.Keys.Union(returnsByDay.Keys).OrderBy(d => d).ToList();
        var rows = new List<SalesReportRowApiDto>();

        foreach (var day in days)
        {
            invoicesByDay.TryGetValue(day, out var dayInvoices);
            returnsByDay.TryGetValue(day, out var dayReturns);
            dayInvoices ??= [];
            dayReturns ??= [];

            var revenue = dayInvoices.Sum(x => x.SubtotalAmount);
            var discount = dayInvoices.Sum(x => x.DiscountAmount);
            var goods = dayInvoices.Sum(x => x.SubtotalAmount + x.DiscountAmount);
            var returnValue = dayReturns.Sum(x => x.ReturnSubtotalAmount);
            var bucket = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            rows.Add(new SalesReportRowApiDto
            {
                RowKind = "group",
                BucketDate = bucket,
                TimeLabel = day.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                InvoiceCount = dayInvoices.Count,
                ReturnCount = dayReturns.Count,
                GoodsAmount = goods,
                DiscountAmount = discount,
                Revenue = revenue,
                ReturnValue = returnValue,
                NetRevenue = revenue - returnValue,
            });

            foreach (var inv in dayInvoices)
            {
                rows.Add(new SalesReportRowApiDto
                {
                    RowKind = "detail",
                    BucketDate = bucket,
                    Id = inv.Id,
                    Code = inv.Code,
                    OccurredAtUtc = inv.CreatedAtUtc,
                    CustomerName = inv.CustomerName,
                    SellerDisplayName = inv.SellerDisplayName,
                    GoodsAmount = inv.SubtotalAmount + inv.DiscountAmount,
                    DiscountAmount = inv.DiscountAmount,
                    Revenue = inv.SubtotalAmount,
                    TimeLabel = inv.Code,
                });
            }
        }

        return rows;
    }
}
