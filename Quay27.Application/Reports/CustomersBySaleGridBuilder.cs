namespace Quay27.Application.Reports;

public static class CustomersBySaleGridBuilder
{
    public static string CustomerKey(string code, string name) => $"{code}\u001f{name}";

    public static IReadOnlyList<CustomersReportRowApiDto> Build(
        IReadOnlyList<CustomersBySaleInvoiceSnapshot> invoices,
        IReadOnlyList<CustomersBySaleReturnSnapshot> returns)
    {
        var invoicesByCustomer = invoices
            .GroupBy(x => CustomerKey(x.CustomerCode, x.CustomerName))
            .ToDictionary(g => g.Key, g => g.OrderBy(x => x.CreatedAtUtc).ToList());

        var returnsByCustomer = returns
            .GroupBy(x => CustomerKey(x.CustomerCode, x.CustomerName))
            .ToDictionary(g => g.Key, g => g.ToList());

        var keys = invoicesByCustomer.Keys.Union(returnsByCustomer.Keys).ToList();
        var rows = new List<CustomersReportRowApiDto>();

        foreach (var key in keys
            .Select(k =>
            {
                invoicesByCustomer.TryGetValue(k, out var invs);
                returnsByCustomer.TryGetValue(k, out var rets);
                var code = invs?.FirstOrDefault()?.CustomerCode ?? rets?.FirstOrDefault()?.CustomerCode ?? "";
                var name = invs?.FirstOrDefault()?.CustomerName ?? rets?.FirstOrDefault()?.CustomerName ?? "Khách lẻ";
                var revenue = invs?.Sum(x => x.SubtotalAmount) ?? 0m;
                var returnValue = rets?.Sum(x => x.ReturnSubtotalAmount) ?? 0m;
                return (Key: k, Code: code, Name: name, Revenue: revenue, ReturnValue: returnValue, Net: revenue - returnValue);
            })
            .OrderByDescending(x => x.Net)
            .ThenBy(x => x.Code))
        {
            invoicesByCustomer.TryGetValue(key.Key, out var customerInvoices);
            returnsByCustomer.TryGetValue(key.Key, out var customerReturns);
            customerInvoices ??= [];
            customerReturns ??= [];

            var goods = customerInvoices.Sum(x => x.SubtotalAmount + x.DiscountAmount);
            var discount = customerInvoices.Sum(x => x.DiscountAmount);

            rows.Add(new CustomersReportRowApiDto
            {
                RowKind = "group",
                CustomerCode = key.Code,
                CustomerName = key.Name,
                InvoiceCount = customerInvoices.Count,
                ReturnCount = customerReturns.Count,
                GoodsAmount = goods,
                DiscountAmount = discount,
                Revenue = key.Revenue,
                ReturnValue = key.ReturnValue,
                NetRevenue = key.Net,
            });

            foreach (var inv in customerInvoices)
            {
                rows.Add(new CustomersReportRowApiDto
                {
                    RowKind = "detail",
                    CustomerCode = key.Code,
                    CustomerName = key.Name,
                    Id = inv.Id,
                    Code = inv.Code,
                    OccurredAtUtc = inv.CreatedAtUtc,
                    SellerDisplayName = inv.SellerDisplayName,
                    Quantity = inv.Quantity,
                    GoodsAmount = inv.SubtotalAmount + inv.DiscountAmount,
                    DiscountAmount = inv.DiscountAmount,
                    Revenue = inv.SubtotalAmount,
                });
            }
        }

        return rows;
    }
}
