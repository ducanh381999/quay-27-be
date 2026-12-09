using Quay27.Application.Reports;

namespace Quay27.Products.Tests;

public sealed class SalesByStaffGridBuilderTests
{
    [Fact]
    public void Builds_staff_then_days_then_invoices()
    {
        var sellerA = Guid.NewGuid();
        var sellerB = Guid.NewGuid();
        var day1 = new DateTime(2026, 5, 7, 3, 0, 0, DateTimeKind.Utc);
        var day2 = new DateTime(2026, 5, 8, 3, 0, 0, DateTimeKind.Utc);
        var inv1 = Guid.NewGuid();
        var inv2 = Guid.NewGuid();
        var inv3 = Guid.NewGuid();

        var invoices = new[]
        {
            new SalesByStaffInvoiceSnapshot
            {
                Id = inv1,
                Code = "HD1",
                CreatedAtUtc = day1,
                CustomerName = "C1",
                SellerUserId = sellerA,
                SellerDisplayName = "Alice",
                SubtotalAmount = 1000m,
            },
            new SalesByStaffInvoiceSnapshot
            {
                Id = inv2,
                Code = "HD2",
                CreatedAtUtc = day1.AddHours(1),
                CustomerName = "C2",
                SellerUserId = sellerA,
                SellerDisplayName = "Alice",
                SubtotalAmount = 500m,
            },
            new SalesByStaffInvoiceSnapshot
            {
                Id = inv3,
                Code = "HD3",
                CreatedAtUtc = day2,
                CustomerName = "C3",
                SellerUserId = sellerB,
                SellerDisplayName = "Bob",
                SubtotalAmount = 200m,
            },
        };

        var returns = new[]
        {
            new SalesByStaffReturnSnapshot
            {
                CreatedAtUtc = day1,
                SellerUserId = sellerA,
                SellerDisplayName = "Alice",
                ReturnSubtotalAmount = 50m,
            },
        };

        var rows = SalesByStaffGridBuilder.Build(invoices, returns);

        var staffGroups = rows.Where(r => r.RowKind == "group" && r.BucketDate is null).ToList();
        Assert.Equal(2, staffGroups.Count);

        var alice = staffGroups.Single(r => r.SellerUserId == sellerA);
        Assert.Equal("Alice", alice.SellerDisplayName);
        Assert.Equal(1500m, alice.Revenue);
        Assert.Equal(50m, alice.ReturnValue);
        Assert.Equal(1450m, alice.NetRevenue);
        Assert.Equal(2, alice.InvoiceCount);

        var aliceDays = rows
            .Where(r => r.RowKind == "group" && r.SellerUserId == sellerA && r.BucketDate is not null)
            .ToList();
        Assert.Single(aliceDays);
        Assert.Equal(1500m, aliceDays[0].Revenue);
        Assert.Equal(50m, aliceDays[0].ReturnValue);

        var aliceDetails = rows
            .Where(r => r.RowKind == "detail" && r.SellerUserId == sellerA)
            .ToList();
        Assert.Equal(2, aliceDetails.Count);
        Assert.Equal(1500m, aliceDetails.Sum(r => r.Revenue));
        Assert.Equal(inv1, aliceDetails[0].Id);

        var bob = staffGroups.Single(r => r.SellerUserId == sellerB);
        Assert.Equal(200m, bob.Revenue);
        Assert.Equal(0m, bob.ReturnValue);
        Assert.Equal(200m, bob.NetRevenue);
    }

    [Fact]
    public void Null_seller_uses_unknown_label()
    {
        var invoices = new[]
        {
            new SalesByStaffInvoiceSnapshot
            {
                Id = Guid.NewGuid(),
                Code = "HD1",
                CreatedAtUtc = new DateTime(2026, 5, 7, 3, 0, 0, DateTimeKind.Utc),
                SellerUserId = null,
                SellerDisplayName = "",
                SubtotalAmount = 100m,
            },
        };

        var rows = SalesByStaffGridBuilder.Build(invoices, []);
        var staff = rows.Single(r => r.RowKind == "group" && r.BucketDate is null);
        Assert.Equal(Guid.Empty, staff.SellerUserId);
        Assert.Equal(SalesByStaffGridBuilder.UnknownSellerLabel, staff.SellerDisplayName);
    }
}
