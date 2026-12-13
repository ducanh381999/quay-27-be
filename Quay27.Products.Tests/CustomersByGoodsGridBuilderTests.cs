using Quay27.Application.Reports;

namespace Quay27.Products.Tests;

public sealed class CustomersByGoodsGridBuilderTests
{
    private static readonly Guid ProductA = Guid.NewGuid();
    private static readonly Guid ProductB = Guid.NewGuid();
    private static readonly Guid Inv1 = Guid.NewGuid();
    private static readonly Guid Inv2 = Guid.NewGuid();

    [Fact]
    public void Builds_customer_groups_and_invoice_details_when_gop_off()
    {
        var day = new DateTime(2026, 12, 1, 3, 0, 0, DateTimeKind.Utc);
        var sales = new[]
        {
            new CustomersByGoodsSaleLineSnapshot
            {
                InvoiceId = Inv1,
                InvoiceCode = "HD1",
                InvoiceCreatedAtUtc = day,
                CustomerCode = "KH1",
                CustomerName = "Alice",
                ProductId = ProductA,
                ProductCode = "P1",
                ProductName = "Item A",
                Quantity = 2,
                LineTotal = 1000m,
            },
            new CustomersByGoodsSaleLineSnapshot
            {
                InvoiceId = Inv1,
                InvoiceCode = "HD1",
                InvoiceCreatedAtUtc = day,
                CustomerCode = "KH1",
                CustomerName = "Alice",
                ProductId = ProductB,
                ProductCode = "P2",
                ProductName = "Item B",
                Quantity = 1,
                LineTotal = 500m,
            },
            new CustomersByGoodsSaleLineSnapshot
            {
                InvoiceId = Inv2,
                InvoiceCode = "HD2",
                InvoiceCreatedAtUtc = day.AddHours(1),
                CustomerCode = "KH1",
                CustomerName = "Alice",
                ProductId = ProductA,
                ProductCode = "P1",
                ProductName = "Item A",
                Quantity = 3,
                LineTotal = 1500m,
            },
        };

        var returns = new[]
        {
            new CustomersByGoodsReturnLineSnapshot
            {
                CustomerCode = "KH1",
                CustomerName = "Alice",
                ProductId = ProductA,
                ProductCode = "P1",
                ProductName = "Item A",
                Quantity = 1,
                LineTotal = 200m,
            },
        };

        var rows = CustomersByGoodsGridBuilder.Build(sales, returns, groupSameProducts: false);

        var alice = rows.First(r => r.RowKind == "group");
        Assert.Equal(6, alice.QtySold);
        Assert.Equal(3000m, alice.Revenue);
        Assert.Equal(1, alice.QtyReturned);
        Assert.Equal(200m, alice.ReturnValue);
        Assert.Equal(2800m, alice.NetRevenue);

        var invoices = rows.Where(r => r.RowKind == "detail").ToList();
        Assert.Equal(2, invoices.Count);
        Assert.All(invoices, r => Assert.Equal("invoice", r.EntryType));
        Assert.Equal(1500m, invoices.First(r => r.Code == "HD1").Revenue);
        Assert.Equal(3, invoices.First(r => r.Code == "HD1").Quantity);
        Assert.Equal(3000m, invoices.Sum(r => r.Revenue));
    }

    [Fact]
    public void Gop_on_collapses_same_ProductId_into_product_details()
    {
        var day = new DateTime(2026, 12, 1, 3, 0, 0, DateTimeKind.Utc);
        var sales = new[]
        {
            new CustomersByGoodsSaleLineSnapshot
            {
                InvoiceId = Inv1,
                InvoiceCode = "HD1",
                InvoiceCreatedAtUtc = day,
                CustomerCode = "KH1",
                CustomerName = "Alice",
                ProductId = ProductA,
                ProductCode = "P1",
                ProductName = "Item A",
                Quantity = 2,
                LineTotal = 1000m,
            },
            new CustomersByGoodsSaleLineSnapshot
            {
                InvoiceId = Inv2,
                InvoiceCode = "HD2",
                InvoiceCreatedAtUtc = day.AddHours(1),
                CustomerCode = "KH1",
                CustomerName = "Alice",
                ProductId = ProductA,
                ProductCode = "P1",
                ProductName = "Item A",
                Quantity = 3,
                LineTotal = 1500m,
            },
            new CustomersByGoodsSaleLineSnapshot
            {
                InvoiceId = Inv1,
                InvoiceCode = "HD1",
                InvoiceCreatedAtUtc = day,
                CustomerCode = "KH1",
                CustomerName = "Alice",
                ProductId = ProductB,
                ProductCode = "P2",
                ProductName = "Item B",
                Quantity = 1,
                LineTotal = 400m,
            },
        };

        var returns = new[]
        {
            new CustomersByGoodsReturnLineSnapshot
            {
                CustomerCode = "KH1",
                CustomerName = "Alice",
                ProductId = ProductA,
                ProductCode = "P1",
                ProductName = "Item A",
                Quantity = 1,
                LineTotal = 200m,
            },
        };

        var rows = CustomersByGoodsGridBuilder.Build(sales, returns, groupSameProducts: true);

        var products = rows.Where(r => r.RowKind == "detail").ToList();
        Assert.Equal(2, products.Count);
        Assert.All(products, r => Assert.Equal("product", r.EntryType));

        var p1 = products.First(r => r.Code == "P1");
        Assert.Equal(5, p1.QtySold);
        Assert.Equal(2500m, p1.Revenue);
        Assert.Equal(1, p1.QtyReturned);
        Assert.Equal(200m, p1.ReturnValue);
        Assert.Equal(2300m, p1.NetRevenue);

        var group = rows.First(r => r.RowKind == "group");
        Assert.Equal(products.Sum(r => r.QtySold ?? 0), group.QtySold);
        Assert.Equal(products.Sum(r => r.Revenue), group.Revenue);
        Assert.Equal(products.Sum(r => r.ReturnValue), group.ReturnValue);
        Assert.Equal(group.Revenue - group.ReturnValue, group.NetRevenue);
    }
}
