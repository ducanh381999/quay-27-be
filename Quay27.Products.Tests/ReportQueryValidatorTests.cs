using Quay27.Application.Reports;

namespace Quay27.Products.Tests;

public sealed class ReportQueryValidatorTests
{
    private static EndOfDayReportQuery BaseQuery(
        string timeMode = "singleDay",
        string? customFrom = null,
        string? customTo = null,
        string displayMode = "vertical",
        string viewMode = "table") =>
        new(
            displayMode,
            "sales",
            timeMode,
            "2026-12-04",
            "00:00",
            "23:59",
            customFrom,
            customTo,
            null,
            null,
            null,
            null,
            null,
            ViewMode: viewMode);

    [Fact]
    public void ValidateCommon_accepts_valid_query()
    {
        ReportQueryValidator.ValidateCommon(BaseQuery());
    }

    [Fact]
    public void ValidateCommon_rejects_bad_viewMode()
    {
        var ex = Assert.Throws<InvalidOperationException>(
            () => ReportQueryValidator.ValidateCommon(BaseQuery(viewMode: "pdf")));
        Assert.Contains("viewMode", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ValidateCommon_rejects_bad_displayMode()
    {
        var ex = Assert.Throws<InvalidOperationException>(
            () => ReportQueryValidator.ValidateCommon(BaseQuery(displayMode: "grid")));
        Assert.Contains("displayMode", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ValidateCommon_rejects_inverted_custom_dates()
    {
        var q = BaseQuery(timeMode: "custom", customFrom: "2026-12-10", customTo: "2026-12-01");
        var ex = Assert.Throws<InvalidOperationException>(
            () => ReportQueryValidator.ValidateCommon(q));
        Assert.Contains("Khoảng thời gian không hợp lệ", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ResolveRange_rejects_inverted_custom_dates()
    {
        var q = BaseQuery(timeMode: "custom", customFrom: "2026-12-10", customTo: "2026-12-01");
        Assert.Throws<InvalidOperationException>(() => EndOfDayReportTimeRange.Resolve(q));
    }

    [Fact]
    public void ValidateCommon_allows_equal_custom_dates()
    {
        ReportQueryValidator.ValidateCommon(
            BaseQuery(timeMode: "custom", customFrom: "2026-12-04", customTo: "2026-12-04"));
    }
}
