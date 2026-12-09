namespace Quay27.Application.Reports;

public static class CustomersByGoodsGridBuilder
{
    public static string CustomerKey(string code, string name) =>
        CustomersBySaleGridBuilder.CustomerKey(code, name);

    public static IReadOnlyList<CustomersReportRowApiDto> Build(
        IReadOnlyList<CustomersByGoodsSaleLineSnapshot> sales,
        IReadOnlyList<CustomersByGoodsReturnLineSnapshot> returns,
        bool groupSameProducts)
    {
        var salesByCustomer = sales
            .GroupBy(x => CustomerKey(x.CustomerCode, x.CustomerName))
            .ToDictionary(g => g.Key, g => g.ToList());

        var returnsByCustomer = returns
            .GroupBy(x => CustomerKey(x.CustomerCode, x.CustomerName))
            .ToDictionary(g => g.Key, g => g.ToList());

        var keys = salesByCustomer.Keys.Union(returnsByCustomer.Keys).ToList();
        var rows = new List<CustomersReportRowApiDto>();

        foreach (var key in keys
            .Select(k =>
            {
                salesByCustomer.TryGetValue(k, out var saleLines);
                returnsByCustomer.TryGetValue(k, out var retLines);
                saleLines ??= [];
                retLines ??= [];
                var code = saleLines.FirstOrDefault()?.CustomerCode
                    ?? retLines.FirstOrDefault()?.CustomerCode
                    ?? "";
                var name = saleLines.FirstOrDefault()?.CustomerName
                    ?? retLines.FirstOrDefault()?.CustomerName
                    ?? "Khách lẻ";
                var qtySold = saleLines.Sum(x => x.Quantity);
                var revenue = saleLines.Sum(x => x.LineTotal);
                var qtyReturned = retLines.Sum(x => x.Quantity);
                var returnValue = retLines.Sum(x => x.LineTotal);
                var net = revenue - returnValue;
                return (
                    Key: k,
                    Code: code,
                    Name: name,
                    QtySold: qtySold,
                    Revenue: revenue,
                    QtyReturned: qtyReturned,
                    ReturnValue: returnValue,
                    Net: net,
                    Sales: saleLines,
                    Returns: retLines);
            })
            .OrderByDescending(x => x.Net)
            .ThenBy(x => x.Code))
        {
            rows.Add(new CustomersReportRowApiDto
            {
                RowKind = "group",
                CustomerCode = key.Code,
                CustomerName = key.Name,
                QtySold = key.QtySold,
                Quantity = key.QtySold,
                QtyReturned = key.QtyReturned,
                Revenue = key.Revenue,
                ReturnValue = key.ReturnValue,
                NetRevenue = key.Net,
            });

            if (groupSameProducts)
            {
                var saleByProduct = key.Sales
                    .GroupBy(x => x.ProductId)
                    .ToDictionary(
                        g => g.Key,
                        g => (
                            Code: g.First().ProductCode,
                            Name: g.First().ProductName,
                            Qty: g.Sum(x => x.Quantity),
                            Value: g.Sum(x => x.LineTotal)));

                var returnByProduct = key.Returns
                    .GroupBy(x => x.ProductId)
                    .ToDictionary(
                        g => g.Key,
                        g => (
                            Code: g.First().ProductCode,
                            Name: g.First().ProductName,
                            Qty: g.Sum(x => x.Quantity),
                            Value: g.Sum(x => x.LineTotal)));

                foreach (var productId in saleByProduct.Keys.Union(returnByProduct.Keys)
                    .OrderBy(id =>
                    {
                        saleByProduct.TryGetValue(id, out var s);
                        returnByProduct.TryGetValue(id, out var r);
                        return !string.IsNullOrWhiteSpace(s.Code) ? s.Code : r.Code;
                    }))
                {
                    saleByProduct.TryGetValue(productId, out var sale);
                    returnByProduct.TryGetValue(productId, out var ret);
                    var code = !string.IsNullOrWhiteSpace(sale.Code) ? sale.Code : ret.Code;
                    var name = !string.IsNullOrWhiteSpace(sale.Name) ? sale.Name : ret.Name;
                    rows.Add(new CustomersReportRowApiDto
                    {
                        RowKind = "detail",
                        EntryType = "product",
                        CustomerCode = key.Code,
                        CustomerName = key.Name,
                        Id = productId,
                        Code = code ?? "",
                        ProductName = name ?? "",
                        QtySold = sale.Qty,
                        Quantity = sale.Qty,
                        QtyReturned = ret.Qty,
                        Revenue = sale.Value,
                        ReturnValue = ret.Value,
                        NetRevenue = sale.Value - ret.Value,
                    });
                }
            }
            else
            {
                foreach (var inv in key.Sales
                    .GroupBy(x => x.InvoiceId)
                    .Select(g =>
                    {
                        var first = g.First();
                        return (
                            Id: first.InvoiceId,
                            Code: first.InvoiceCode,
                            At: first.InvoiceCreatedAtUtc,
                            Qty: g.Sum(x => x.Quantity),
                            Revenue: g.Sum(x => x.LineTotal));
                    })
                    .OrderBy(x => x.At)
                    .ThenBy(x => x.Code))
                {
                    rows.Add(new CustomersReportRowApiDto
                    {
                        RowKind = "detail",
                        EntryType = "invoice",
                        CustomerCode = key.Code,
                        CustomerName = key.Name,
                        Id = inv.Id,
                        Code = inv.Code,
                        OccurredAtUtc = inv.At,
                        Quantity = inv.Qty,
                        QtySold = inv.Qty,
                        Revenue = inv.Revenue,
                        ReturnValue = 0m,
                        NetRevenue = inv.Revenue,
                    });
                }
            }
        }

        return rows;
    }
}
