using Quay27.Application.Reports;

namespace Quay27.Products.Tests;

public sealed class SalesByProfitGridBuilderTests
{
    [Fact]
    public void Builds_group_then_details_with_cost_and_profit()
    {
        var day1 = new DateTime(2026, 5, 7, 3, 0, 0, DateTimeKind.Utc); // VN 10:00 07/05
        var day2 = new DateTime(2026, 5, 8, 3, 0, 0, DateTimeKind.Utc);
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var c = Guid.NewGuid();

        var invoices = new[]
        {
            new SalesByProfitInvoiceSnapshot
            {
                Id = a,
                Code = "HD1",
                CreatedAtUtc = day1,
                CustomerName = "A",
                SubtotalAmount = 1000m,
                DiscountAmount = 100m,
                TotalCostAmount = 400m,
            },
            new SalesByProfitInvoiceSnapshot
            {
                Id = b,
                Code = "HD2",
                CreatedAtUtc = day1.AddHours(1),
                CustomerName = "B",
                SubtotalAmount = 500m,
                DiscountAmount = 0m,
                TotalCostAmount = 200m,
            },
            new SalesByProfitInvoiceSnapshot
            {
                Id = c,
                Code = "HD3",
                CreatedAtUtc = day2,
                CustomerName = "C",
                SubtotalAmount = 200m,
                DiscountAmount = 0m,
                TotalCostAmount = 50m,
            },
        };

        var rows = SalesByProfitGridBuilder.Build(invoices);

        Assert.Equal(5, rows.Count); // 2 groups + 3 details
        Assert.Equal(2, rows.Count(r => r.RowKind == "group"));
        Assert.Equal(3, rows.Count(r => r.RowKind == "detail"));

        var g1 = rows[0];
        Assert.Equal("group", g1.RowKind);
        Assert.Equal(2, g1.InvoiceCount);
        Assert.Equal(1500m, g1.Revenue);
        Assert.Equal(1600m, g1.GoodsAmount);
        Assert.Equal(100m, g1.DiscountAmount);
        Assert.Equal(600m, g1.TotalCostAmount);
        Assert.Equal(900m, g1.GrossProfit);

        Assert.Equal(a, rows[1].Id);
        Assert.Equal(600m, rows[1].GrossProfit);
        Assert.Equal(b, rows[2].Id);
        Assert.Equal(300m, rows[2].GrossProfit);
        Assert.Equal(900m, rows.Skip(1).Take(2).Sum(r => r.GrossProfit ?? 0m));

        var g2 = rows[3];
        Assert.Equal(200m, g2.Revenue);
        Assert.Equal(50m, g2.TotalCostAmount);
        Assert.Equal(150m, g2.GrossProfit);
        Assert.Equal(150m, rows[4].GrossProfit);
    }
}
