using Quay27.Application.Reports;

namespace Quay27.Products.Tests;

public sealed class SalesByReturnsGridBuilderTests
{
    [Fact]
    public void Builds_group_then_details_per_day()
    {
        var day1 = new DateTime(2026, 5, 7, 3, 0, 0, DateTimeKind.Utc); // VN 10:00 07/05
        var day2 = new DateTime(2026, 5, 8, 3, 0, 0, DateTimeKind.Utc);
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var c = Guid.NewGuid();

        var returns = new[]
        {
            new SalesByReturnsReturnSnapshot
            {
                Id = a,
                Code = "TH1",
                CreatedAtUtc = day1,
                CustomerName = "A",
                ReturnSubtotalAmount = 100m,
            },
            new SalesByReturnsReturnSnapshot
            {
                Id = b,
                Code = "TH2",
                CreatedAtUtc = day1.AddHours(1),
                CustomerName = "B",
                ReturnSubtotalAmount = 50m,
            },
            new SalesByReturnsReturnSnapshot
            {
                Id = c,
                Code = "TH3",
                CreatedAtUtc = day2,
                CustomerName = "C",
                ReturnSubtotalAmount = 200m,
            },
        };

        var rows = SalesByReturnsGridBuilder.Build(returns);

        Assert.Equal(5, rows.Count); // 2 groups + 3 details
        Assert.Equal(2, rows.Count(r => r.RowKind == "group"));
        Assert.Equal(3, rows.Count(r => r.RowKind == "detail"));

        var g1 = rows[0];
        Assert.Equal("group", g1.RowKind);
        Assert.Equal(2, g1.ReturnCount);
        Assert.Equal(150m, g1.ReturnValue);
        Assert.Equal(150m, rows.Skip(1).Take(2).Sum(r => r.ReturnValue));

        Assert.Equal(a, rows[1].Id);
        Assert.Equal("TH1", rows[1].Code);
        Assert.Equal(b, rows[2].Id);

        var g2 = rows[3];
        Assert.Equal(1, g2.ReturnCount);
        Assert.Equal(200m, g2.ReturnValue);
        Assert.Equal(c, rows[4].Id);
        Assert.Equal(200m, rows[4].ReturnValue);
    }

    [Fact]
    public void Returns_empty_when_no_returns()
    {
        Assert.Empty(SalesByReturnsGridBuilder.Build([]));
    }
}
