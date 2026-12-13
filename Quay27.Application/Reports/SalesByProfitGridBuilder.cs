using System.Globalization;
using Quay27.Application.Common;

namespace Quay27.Application.Reports;

public static class SalesByProfitGridBuilder
{
    public static IReadOnlyList<SalesReportRowApiDto> Build(
        IReadOnlyList<SalesByProfitInvoiceSnapshot> invoices)
    {
        var invoicesByDay = invoices
            .GroupBy(x => VietnamDate.ToVietnamDate(x.CreatedAtUtc))
            .ToDictionary(g => g.Key, g => g.OrderBy(x => x.CreatedAtUtc).ToList());

        var days = invoicesByDay.Keys.OrderBy(d => d).ToList();
        var rows = new List<SalesReportRowApiDto>();

        foreach (var day in days)
        {
            var dayInvoices = invoicesByDay[day];
            var revenue = dayInvoices.Sum(x => x.SubtotalAmount);
            var discount = dayInvoices.Sum(x => x.DiscountAmount);
            var goods = dayInvoices.Sum(x => x.SubtotalAmount + x.DiscountAmount);
            var totalCost = dayInvoices.Sum(x => x.TotalCostAmount);
            var bucket = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            rows.Add(new SalesReportRowApiDto
            {
                RowKind = "group",
                BucketDate = bucket,
                TimeLabel = day.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                InvoiceCount = dayInvoices.Count,
                GoodsAmount = goods,
                DiscountAmount = discount,
                Revenue = revenue,
                TotalCostAmount = totalCost,
                GrossProfit = revenue - totalCost,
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
                    TotalCostAmount = inv.TotalCostAmount,
                    GrossProfit = inv.SubtotalAmount - inv.TotalCostAmount,
                    TimeLabel = inv.Code,
                });
            }
        }

        return rows;
    }
}
