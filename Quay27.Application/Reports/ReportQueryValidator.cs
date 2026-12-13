namespace Quay27.Application.Reports;

public static class ReportQueryValidator
{
    public static void ValidateCommon(EndOfDayReportQuery query)
    {
        var display = (query.DisplayMode ?? "vertical").Trim();
        if (!string.Equals(display, "vertical", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(display, "horizontal", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("displayMode phải là 'vertical' hoặc 'horizontal'.");
        }

        var viewMode = (query.ViewMode ?? "table").Trim();
        if (!string.Equals(viewMode, "table", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(viewMode, "chart", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("viewMode phải là 'table' hoặc 'chart'.");
        }

        if (string.Equals(query.TimeMode, "custom", StringComparison.OrdinalIgnoreCase))
        {
            var fromDate = ParseDate(query.CustomDateFrom);
            var toDate = ParseDate(query.CustomDateTo);
            if (fromDate.HasValue && toDate.HasValue && toDate.Value.Date < fromDate.Value.Date)
            {
                throw new InvalidOperationException(
                    "Khoảng thời gian không hợp lệ: ngày bắt đầu phải nhỏ hơn hoặc bằng ngày kết thúc.");
            }
        }
    }

    private static DateTime? ParseDate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        return DateTime.TryParse(value.Trim(), out var d) ? d.Date : null;
    }
}
