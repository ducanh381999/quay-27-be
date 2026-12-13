using System.Globalization;
using Quay27.Application.Common;

namespace Quay27.Application.Reports;

public static class SalesByInvoiceDiscountGridBuilder
{
    /// <summary>
    /// Day group rows only for invoices with DiscountAmount &gt; 0.
    /// </summary>
    public static IReadOnlyList<SalesReportRowApiDto> Build(
        IReadOnlyList<SalesByTimeInvoiceSnapshot> invoices)
    {
        var discounted = invoices.Where(x => x.DiscountAmount > 0m).ToList();
        var invoicesByDay = discounted
            .GroupBy(x => VietnamDate.ToVietnamDate(x.CreatedAtUtc))
            .ToDictionary(g => g.Key, g => g.OrderBy(x => x.CreatedAtUtc).ToList());

        var days = invoicesByDay.Keys.OrderBy(d => d).ToList();
        var rows = new List<SalesReportRowApiDto>();

        foreach (var day in days)
        {
            var dayInvoices = invoicesByDay[day];
            var discount = dayInvoices.Sum(x => x.DiscountAmount);
            var goods = dayInvoices.Sum(x => x.SubtotalAmount + x.DiscountAmount);
            var bucket = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            rows.Add(new SalesReportRowApiDto
            {
                RowKind = "group",
                BucketDate = bucket,
                TimeLabel = day.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                InvoiceCount = dayInvoices.Count,
                GoodsAmount = goods,
                DiscountAmount = discount,
                Revenue = dayInvoices.Sum(x => x.SubtotalAmount),
            });
        }

        return rows;
    }
}
