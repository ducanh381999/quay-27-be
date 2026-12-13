using Quay27.Application.Reports;

namespace Quay27.Products.Tests;

public sealed class ReportConcernCatalogTests
{
    [Theory]
    [InlineData("sales", "time", "time")]
    [InlineData("sales", "sales", "time")]
    [InlineData("sales", "TIME", "time")]
    [InlineData("sales", "profit", "profit")]
    [InlineData("sales", "invoiceDiscount", "invoiceDiscount")]
    [InlineData("sales", "returns", "returns")]
    [InlineData("sales", "staff", "staff")]
    [InlineData("products", "products", "bySale")]
    [InlineData("products", "bySale", "bySale")]
    [InlineData("customers", "customers", "bySale")]
    [InlineData("customers", "profit", "profit")]
    [InlineData("customers", "debt", "debt")]
    [InlineData("customers", "goodsByCustomer", "goodsByCustomer")]
    [InlineData("suppliers", "suppliers", "purchase")]
    [InlineData("orders", "orders", "byProduct")]
    [InlineData("end-of-day", "sales", "sales")]
    [InlineData("end-of-day", "cashflow", "cashflow")]
    [InlineData("end-of-day", null, "sales")]
    public void NormalizeConcern_maps_aliases_and_defaults(string reportId, string? raw, string expected)
    {
        Assert.Equal(expected, ReportConcernCatalog.NormalizeConcern(reportId, raw));
    }

    [Theory]
    [InlineData("products", "stockValue")]
    [InlineData("customers", "unknownConcern")]
    [InlineData("suppliers", "debt")]
    [InlineData("orders", "transaction")]
    [InlineData("end-of-day", "profit")]
    public void NormalizeConcern_rejects_unspecified(string reportId, string raw)
    {
        var ex = Assert.Throws<InvalidOperationException>(
            () => ReportConcernCatalog.NormalizeConcern(reportId, raw));
        Assert.Contains("chưa được đặc tả", ex.Message, StringComparison.OrdinalIgnoreCase);
    }
}
