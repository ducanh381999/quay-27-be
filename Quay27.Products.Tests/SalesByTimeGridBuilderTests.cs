using Quay27.Application.Reports;

namespace Quay27.Products.Tests;

public sealed class SalesByTimeGridBuilderTests
{
    [Fact]
    public void Builds_group_then_details_per_day()
    {
        var day1 = new DateTime(2026, 5, 7, 3, 0, 0, DateTimeKind.Utc); // VN 10:00 07/05
        var day2 = new DateTime(2026, 5, 8, 3, 0, 0, DateTimeKind.Utc);
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var c = Guid.NewGuid();

        var invoices = new[]
        {
            new SalesByTimeInvoiceSnapshot
            {
                Id = a,
                Code = "HD1",
                CreatedAtUtc = day1,
                CustomerName = "A",
                SubtotalAmount = 1000m,
                DiscountAmount = 100m,
            },
            new SalesByTimeInvoiceSnapshot
            {
                Id = b,
                Code = "HD2",
                CreatedAtUtc = day1.AddHours(1),
                CustomerName = "B",
                SubtotalAmount = 500m,
                DiscountAmount = 0m,
            },
            new SalesByTimeInvoiceSnapshot
            {
                Id = c,
                Code = "HD3",
                CreatedAtUtc = day2,
                CustomerName = "C",
                SubtotalAmount = 200m,
                DiscountAmount = 0m,
            },
        };

        var returns = new[]
        {
            new SalesByTimeReturnSnapshot { CreatedAtUtc = day1, ReturnSubtotalAmount = 50m },
        };

        var rows = SalesByTimeGridBuilder.Build(invoices, returns);

        Assert.Equal(5, rows.Count); // 2 groups + 3 details
        Assert.Equal(2, rows.Count(r => r.RowKind == "group"));
        Assert.Equal(3, rows.Count(r => r.RowKind == "detail"));

        var g1 = rows[0];
        Assert.Equal("group", g1.RowKind);
        Assert.Equal(2, g1.InvoiceCount);
        Assert.Equal(1, g1.ReturnCount);
        Assert.Equal(1500m, g1.Revenue);
        Assert.Equal(1600m, g1.GoodsAmount);
        Assert.Equal(100m, g1.DiscountAmount);
        Assert.Equal(50m, g1.ReturnValue);
        Assert.Equal(1450m, g1.NetRevenue);

        Assert.Equal(a, rows[1].Id);
        Assert.Equal(b, rows[2].Id);
        Assert.Equal(1500m, rows.Skip(1).Take(2).Sum(r => r.Revenue));
    }
}
