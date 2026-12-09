using Quay27.Application.Reports;

namespace Quay27.Products.Tests;

public sealed class SalesByInvoiceDiscountGridBuilderTests
{
    [Fact]
    public void Builds_day_groups_only_for_discounted_invoices()
    {
        var day1 = new DateTime(2026, 5, 7, 3, 0, 0, DateTimeKind.Utc); // VN 10:00 07/05
        var day2 = new DateTime(2026, 5, 8, 3, 0, 0, DateTimeKind.Utc);

        var invoices = new[]
        {
            new SalesByTimeInvoiceSnapshot
            {
                Id = Guid.NewGuid(),
                Code = "HD1",
                CreatedAtUtc = day1,
                SubtotalAmount = 900m,
                DiscountAmount = 100m,
            },
            new SalesByTimeInvoiceSnapshot
            {
                Id = Guid.NewGuid(),
                Code = "HD2",
                CreatedAtUtc = day1.AddHours(1),
                SubtotalAmount = 500m,
                DiscountAmount = 0m, // omitted
            },
            new SalesByTimeInvoiceSnapshot
            {
                Id = Guid.NewGuid(),
                Code = "HD3",
                CreatedAtUtc = day2,
                SubtotalAmount = 200m,
                DiscountAmount = 50m,
            },
            new SalesByTimeInvoiceSnapshot
            {
                Id = Guid.NewGuid(),
                Code = "HD4",
                CreatedAtUtc = day2.AddHours(2),
                SubtotalAmount = 100m,
                DiscountAmount = 0m, // omitted — day2 still has HD3
            },
        };

        var rows = SalesByInvoiceDiscountGridBuilder.Build(invoices);

        Assert.Equal(2, rows.Count);
        Assert.All(rows, r => Assert.Equal("group", r.RowKind));

        var g1 = rows[0];
        Assert.Equal(1, g1.InvoiceCount);
        Assert.Equal(1000m, g1.GoodsAmount);
        Assert.Equal(100m, g1.DiscountAmount);

        var g2 = rows[1];
        Assert.Equal(1, g2.InvoiceCount);
        Assert.Equal(250m, g2.GoodsAmount);
        Assert.Equal(50m, g2.DiscountAmount);
    }

    [Fact]
    public void Returns_empty_when_no_discounts()
    {
        var invoices = new[]
        {
            new SalesByTimeInvoiceSnapshot
            {
                Id = Guid.NewGuid(),
                Code = "HD1",
                CreatedAtUtc = new DateTime(2026, 5, 7, 3, 0, 0, DateTimeKind.Utc),
                SubtotalAmount = 1000m,
                DiscountAmount = 0m,
            },
        };

        Assert.Empty(SalesByInvoiceDiscountGridBuilder.Build(invoices));
    }
}
