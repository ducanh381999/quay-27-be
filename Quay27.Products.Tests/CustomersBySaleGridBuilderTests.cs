using Quay27.Application.Reports;

namespace Quay27.Products.Tests;

public sealed class CustomersBySaleGridBuilderTests
{
    [Fact]
    public void Builds_customer_groups_then_invoice_details()
    {
        var day = new DateTime(2026, 5, 7, 3, 0, 0, DateTimeKind.Utc);
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var c = Guid.NewGuid();

        var invoices = new[]
        {
            new CustomersBySaleInvoiceSnapshot
            {
                Id = a,
                Code = "HD1",
                CreatedAtUtc = day,
                CustomerCode = "KH1",
                CustomerName = "Alice",
                SellerDisplayName = "Seller1",
                Quantity = 2,
                SubtotalAmount = 1000m,
                DiscountAmount = 100m,
            },
            new CustomersBySaleInvoiceSnapshot
            {
                Id = b,
                Code = "HD2",
                CreatedAtUtc = day.AddHours(1),
                CustomerCode = "KH1",
                CustomerName = "Alice",
                SellerDisplayName = "Seller1",
                Quantity = 1,
                SubtotalAmount = 500m,
                DiscountAmount = 0m,
            },
            new CustomersBySaleInvoiceSnapshot
            {
                Id = c,
                Code = "HD3",
                CreatedAtUtc = day,
                CustomerCode = "KH2",
                CustomerName = "Bob",
                SellerDisplayName = "Seller2",
                Quantity = 5,
                SubtotalAmount = 200m,
                DiscountAmount = 0m,
            },
        };

        var returns = new[]
        {
            new CustomersBySaleReturnSnapshot
            {
                CustomerCode = "KH1",
                CustomerName = "Alice",
                ReturnSubtotalAmount = 50m,
            },
        };

        var rows = CustomersBySaleGridBuilder.Build(invoices, returns);

        Assert.Equal(5, rows.Count); // 2 groups + 3 details
        Assert.Equal(2, rows.Count(r => r.RowKind == "group"));
        Assert.Equal(3, rows.Count(r => r.RowKind == "detail"));

        var alice = rows.First(r => r.RowKind == "group" && r.CustomerCode == "KH1");
        Assert.Equal(2, alice.InvoiceCount);
        Assert.Equal(1, alice.ReturnCount);
        Assert.Equal(1600m, alice.GoodsAmount);
        Assert.Equal(100m, alice.DiscountAmount);
        Assert.Equal(1500m, alice.Revenue);
        Assert.Equal(50m, alice.ReturnValue);
        Assert.Equal(1450m, alice.NetRevenue);

        var aliceDetails = rows.Where(r => r.RowKind == "detail" && r.CustomerCode == "KH1").ToList();
        Assert.Equal(2, aliceDetails.Count);
        Assert.Equal(1500m, aliceDetails.Sum(r => r.Revenue));
        Assert.Equal(a, aliceDetails[0].Id);
        Assert.Equal(2, aliceDetails[0].Quantity);

        var bob = rows.First(r => r.RowKind == "group" && r.CustomerCode == "KH2");
        Assert.Equal(200m, bob.Revenue);
        Assert.Equal(0m, bob.ReturnValue);
        Assert.Equal(200m, bob.NetRevenue);
    }
}
