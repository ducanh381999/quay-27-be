using Quay27.Application.CustomerProfiles;
using Quay27.Application.Reports;

namespace Quay27.Products.Tests;

public sealed class CustomersByDebtGridBuilderTests
{
    [Fact]
    public void Opening_plus_debit_minus_credit_equals_closing_with_period_split()
    {
        var from = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        var to = new DateTime(2026, 12, 5, 23, 59, 59, DateTimeKind.Utc);
        var invId = Guid.NewGuid();
        var payId = Guid.NewGuid();

        var movements = new[]
        {
            // Before period → opening
            new CustomersByDebtMovementSnapshot
            {
                Id = Guid.NewGuid(),
                Code = "HD0",
                OccurredAtUtc = from.AddDays(-2),
                CustomerCode = "KH1",
                CustomerName = "Alice",
                SourceKind = "invoice",
                DebtImpact = 1000m,
            },
            new CustomersByDebtMovementSnapshot
            {
                Id = Guid.NewGuid(),
                Code = null,
                OccurredAtUtc = from.AddDays(-1),
                CustomerCode = "KH1",
                CustomerName = "Alice",
                SourceKind = CustomerReceivableTransactionKinds.Payment,
                DebtImpact = -200m,
            },
            // In period
            new CustomersByDebtMovementSnapshot
            {
                Id = invId,
                Code = "HD1",
                OccurredAtUtc = from.AddHours(2),
                CustomerCode = "KH1",
                CustomerName = "Alice",
                SourceKind = "invoice",
                DebtImpact = 500m,
            },
            new CustomersByDebtMovementSnapshot
            {
                Id = payId,
                Code = null,
                OccurredAtUtc = from.AddDays(1),
                CustomerCode = "KH1",
                CustomerName = "Alice",
                SourceKind = CustomerReceivableTransactionKinds.Payment,
                DebtImpact = -150m,
            },
            new CustomersByDebtMovementSnapshot
            {
                Id = Guid.NewGuid(),
                Code = "TH1",
                OccurredAtUtc = from.AddDays(2),
                CustomerCode = "KH1",
                CustomerName = "Alice",
                SourceKind = "return",
                DebtImpact = -50m,
            },
            // Positive adjustment → ghi nợ
            new CustomersByDebtMovementSnapshot
            {
                Id = Guid.NewGuid(),
                Code = null,
                OccurredAtUtc = from.AddDays(3),
                CustomerCode = "KH1",
                CustomerName = "Alice",
                SourceKind = CustomerReceivableTransactionKinds.Adjustment,
                DebtImpact = 80m,
            },
            // Negative adjustment → ghi có
            new CustomersByDebtMovementSnapshot
            {
                Id = Guid.NewGuid(),
                Code = null,
                OccurredAtUtc = from.AddDays(3).AddHours(1),
                CustomerCode = "KH1",
                CustomerName = "Alice",
                SourceKind = CustomerReceivableTransactionKinds.Adjustment,
                DebtImpact = -30m,
            },
            // Other customer in period only
            new CustomersByDebtMovementSnapshot
            {
                Id = Guid.NewGuid(),
                Code = "HD2",
                OccurredAtUtc = from.AddHours(1),
                CustomerCode = "KH2",
                CustomerName = "Bob",
                SourceKind = "invoice",
                DebtImpact = 200m,
            },
        };

        var rows = CustomersByDebtGridBuilder.Build(movements, from, to);

        var alice = rows.First(r => r.RowKind == "group" && r.CustomerCode == "KH1");
        Assert.Equal(800m, alice.OpeningDebt); // 1000 - 200
        Assert.Equal(580m, alice.DebitAmount); // 500 + 80
        Assert.Equal(230m, alice.CreditAmount); // 150 + 50 + 30
        Assert.Equal(1150m, alice.ClosingDebt); // 800 + 580 - 230

        var aliceDetails = rows.Where(r => r.RowKind == "detail" && r.CustomerCode == "KH1").ToList();
        Assert.Equal(5, aliceDetails.Count);
        Assert.Equal(invId, aliceDetails[0].Id);
        Assert.Equal("Bán hàng", aliceDetails[0].EntryType);
        Assert.Equal(500m, aliceDetails[0].DebitAmount);
        Assert.Equal(0m, aliceDetails[0].CreditAmount);

        var bob = rows.First(r => r.RowKind == "group" && r.CustomerCode == "KH2");
        Assert.Equal(0m, bob.OpeningDebt);
        Assert.Equal(200m, bob.DebitAmount);
        Assert.Equal(0m, bob.CreditAmount);
        Assert.Equal(200m, bob.ClosingDebt);
    }

    [Fact]
    public void Omits_customers_with_all_zero_metrics()
    {
        var from = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        var to = new DateTime(2026, 12, 5, 23, 59, 59, DateTimeKind.Utc);

        var movements = new[]
        {
            new CustomersByDebtMovementSnapshot
            {
                OccurredAtUtc = from.AddDays(-1),
                CustomerCode = "KH0",
                CustomerName = "Zero",
                SourceKind = "invoice",
                DebtImpact = 100m,
            },
            new CustomersByDebtMovementSnapshot
            {
                OccurredAtUtc = from.AddHours(-1),
                CustomerCode = "KH0",
                CustomerName = "Zero",
                SourceKind = CustomerReceivableTransactionKinds.Payment,
                DebtImpact = -100m,
            },
        };

        var rows = CustomersByDebtGridBuilder.Build(movements, from, to);
        Assert.Empty(rows);
    }
}
