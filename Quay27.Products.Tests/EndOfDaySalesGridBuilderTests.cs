using Quay27.Application.Reports;

namespace Quay27.Products.Tests;

public sealed class EndOfDaySalesGridBuilderTests
{
    private static EndOfDaySalesRowDto Row(
        Guid id,
        string code,
        int qty,
        decimal subtotal,
        decimal paid) =>
        new()
        {
            Id = id,
            Code = code,
            CreatedAtUtc = DateTime.UtcNow,
            Quantity = qty,
            SubtotalAmount = subtotal,
            DiscountAmount = 0m,
            PaidAmount = paid,
        };

    [Fact]
    public void Vertical_empty_returns_empty()
    {
        var rows = EndOfDaySalesGridBuilder.Build(Array.Empty<EndOfDaySalesRowDto>(), vertical: true);
        Assert.Empty(rows);
    }

    [Fact]
    public void Vertical_builds_group_then_details()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var sales = new[]
        {
            Row(a, "HD1", 10, 1000m, 1000m),
            Row(b, "HD2", 5, 500m, 500m),
        };

        var rows = EndOfDaySalesGridBuilder.Build(sales, vertical: true);

        Assert.Equal(3, rows.Count);
        var group = rows[0];
        Assert.Equal("group", group.RowKind);
        Assert.Equal(EndOfDaySalesGridBuilder.InvoicesGroupKey, group.GroupKey);
        Assert.Equal("Hóa đơn: 2", group.Code);
        Assert.Equal(15, group.Quantity);
        Assert.Equal(1500m, group.SubtotalAmount);
        Assert.Equal(1500m, group.PaidAmount);
        Assert.Equal(0m, group.OtherRevenue);
        Assert.Equal(0m, group.Vat);
        Assert.Equal(0m, group.Rounding);
        Assert.Equal(0m, group.ReturnFee);
        Assert.Equal(2, group.TransactionCount);

        Assert.All(rows.Skip(1), r => Assert.Equal("detail", r.RowKind));
        Assert.Equal(a, rows[1].Id);
        Assert.Equal("HD1", rows[1].Code);
        Assert.Equal(b, rows[2].Id);
        Assert.Equal(15, rows.Skip(1).Sum(r => r.Quantity ?? 0));
        Assert.Equal(1500m, rows.Skip(1).Sum(r => r.SubtotalAmount ?? 0m));
    }

    [Fact]
    public void Horizontal_is_flat_details_with_ids()
    {
        var id = Guid.NewGuid();
        var sales = new[] { Row(id, "HD9", 3, 300m, 300m) };
        var rows = EndOfDaySalesGridBuilder.Build(sales, vertical: false);

        Assert.Single(rows);
        Assert.Equal("detail", rows[0].RowKind);
        Assert.Equal(id, rows[0].Id);
        Assert.Equal("HD9", rows[0].Code);
        Assert.Null(rows[0].Label);
    }
}
