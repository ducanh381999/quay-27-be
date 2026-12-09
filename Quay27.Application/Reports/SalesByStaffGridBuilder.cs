using System.Globalization;
using Quay27.Application.Common;

namespace Quay27.Application.Reports;

public static class SalesByStaffGridBuilder
{
    public const string UnknownSellerLabel = "Không xác định";

    public static IReadOnlyList<SalesReportRowApiDto> Build(
        IReadOnlyList<SalesByStaffInvoiceSnapshot> invoices,
        IReadOnlyList<SalesByStaffReturnSnapshot> returns)
    {
        static Guid SellerKey(Guid? id) => id ?? Guid.Empty;

        static string SellerLabel(Guid? id, string? displayName)
        {
            if (id is null || id == Guid.Empty)
                return UnknownSellerLabel;
            return string.IsNullOrWhiteSpace(displayName) ? UnknownSellerLabel : displayName.Trim();
        }

        var invoicesBySeller = invoices
            .GroupBy(x => SellerKey(x.SellerUserId))
            .ToDictionary(g => g.Key, g => g.ToList());

        var returnsBySeller = returns
            .GroupBy(x => SellerKey(x.SellerUserId))
            .ToDictionary(g => g.Key, g => g.ToList());

        var sellerIds = invoicesBySeller.Keys.Union(returnsBySeller.Keys).OrderBy(id =>
        {
            invoicesBySeller.TryGetValue(id, out var invs);
            returnsBySeller.TryGetValue(id, out var rets);
            var name = invs?.FirstOrDefault()?.SellerDisplayName
                ?? rets?.FirstOrDefault()?.SellerDisplayName
                ?? "";
            return SellerLabel(id == Guid.Empty ? null : id, name);
        }, StringComparer.OrdinalIgnoreCase).ToList();

        var rows = new List<SalesReportRowApiDto>();

        foreach (var sellerId in sellerIds)
        {
            invoicesBySeller.TryGetValue(sellerId, out var sellerInvoices);
            returnsBySeller.TryGetValue(sellerId, out var sellerReturns);
            sellerInvoices ??= [];
            sellerReturns ??= [];

            var sellerLabel = SellerLabel(
                sellerId == Guid.Empty ? null : sellerId,
                sellerInvoices.FirstOrDefault()?.SellerDisplayName
                    ?? sellerReturns.FirstOrDefault()?.SellerDisplayName);

            var staffRevenue = sellerInvoices.Sum(x => x.SubtotalAmount);
            var staffReturnValue = sellerReturns.Sum(x => x.ReturnSubtotalAmount);

            rows.Add(new SalesReportRowApiDto
            {
                RowKind = "group",
                SellerUserId = sellerId,
                SellerDisplayName = sellerLabel,
                TimeLabel = sellerLabel,
                BucketDate = null,
                InvoiceCount = sellerInvoices.Count,
                ReturnCount = sellerReturns.Count,
                Revenue = staffRevenue,
                ReturnValue = staffReturnValue,
                NetRevenue = staffRevenue - staffReturnValue,
            });

            var invoicesByDay = sellerInvoices
                .GroupBy(x => VietnamDate.ToVietnamDate(x.CreatedAtUtc))
                .ToDictionary(g => g.Key, g => g.OrderBy(x => x.CreatedAtUtc).ToList());

            var returnsByDay = sellerReturns
                .GroupBy(x => VietnamDate.ToVietnamDate(x.CreatedAtUtc))
                .ToDictionary(g => g.Key, g => g.ToList());

            var days = invoicesByDay.Keys.Union(returnsByDay.Keys).OrderBy(d => d).ToList();

            foreach (var day in days)
            {
                invoicesByDay.TryGetValue(day, out var dayInvoices);
                returnsByDay.TryGetValue(day, out var dayReturns);
                dayInvoices ??= [];
                dayReturns ??= [];

                var dayRevenue = dayInvoices.Sum(x => x.SubtotalAmount);
                var dayReturnValue = dayReturns.Sum(x => x.ReturnSubtotalAmount);
                var bucket = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

                rows.Add(new SalesReportRowApiDto
                {
                    RowKind = "group",
                    SellerUserId = sellerId,
                    SellerDisplayName = sellerLabel,
                    BucketDate = bucket,
                    TimeLabel = day.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                    InvoiceCount = dayInvoices.Count,
                    ReturnCount = dayReturns.Count,
                    Revenue = dayRevenue,
                    ReturnValue = dayReturnValue,
                    NetRevenue = dayRevenue - dayReturnValue,
                });

                foreach (var inv in dayInvoices)
                {
                    rows.Add(new SalesReportRowApiDto
                    {
                        RowKind = "detail",
                        SellerUserId = sellerId,
                        SellerDisplayName = sellerLabel,
                        BucketDate = bucket,
                        Id = inv.Id,
                        Code = inv.Code,
                        OccurredAtUtc = inv.CreatedAtUtc,
                        CustomerName = inv.CustomerName,
                        Revenue = inv.SubtotalAmount,
                        TimeLabel = inv.Code,
                    });
                }
            }
        }

        return rows;
    }
}
