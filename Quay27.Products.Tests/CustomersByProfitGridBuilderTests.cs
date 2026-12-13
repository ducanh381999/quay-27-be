using Quay27.Application.Reports;

namespace Quay27.Products.Tests;

public sealed class CustomersByProfitGridBuilderTests
{
    [Fact]
    public void Builds_customer_groups_then_invoice_details_with_cost_and_profit()
    {
        var day = new DateTime(2026, 5, 7, 3, 0, 0, DateTimeKind.Utc);
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var c = Guid.NewGuid();

        var invoices = new[]
        {
            new CustomersByProfitInvoiceSnapshot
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
                TotalCostAmount = 400m,
            },
            new CustomersByProfitInvoiceSnapshot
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
                TotalCostAmount = 200m,
            },
            new CustomersByProfitInvoiceSnapshot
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
                TotalCostAmount = 50m,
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

        var rows = CustomersByProfitGridBuilder.Build(invoices, returns);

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
        Assert.Equal(600m, alice.TotalCostAmount);
        Assert.Equal(850m, alice.GrossProfit); // net 1450 - cost 600

        var aliceDetails = rows.Where(r => r.RowKind == "detail" && r.CustomerCode == "KH1").ToList();
        Assert.Equal(2, aliceDetails.Count);
        Assert.Equal(1500m, aliceDetails.Sum(r => r.Revenue));
        Assert.Equal(600m, aliceDetails.Sum(r => r.TotalCostAmount ?? 0m));
        Assert.Equal(900m, aliceDetails.Sum(r => r.GrossProfit ?? 0m)); // invoice-level: revenue - cost
        Assert.Equal(a, aliceDetails[0].Id);
        Assert.Equal(600m, aliceDetails[0].GrossProfit);

        var bob = rows.First(r => r.RowKind == "group" && r.CustomerCode == "KH2");
        Assert.Equal(200m, bob.Revenue);
        Assert.Equal(0m, bob.ReturnValue);
        Assert.Equal(200m, bob.NetRevenue);
        Assert.Equal(50m, bob.TotalCostAmount);
        Assert.Equal(150m, bob.GrossProfit);
    }
}
