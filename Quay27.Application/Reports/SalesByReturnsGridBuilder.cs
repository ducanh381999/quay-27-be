using System.Globalization;
using Quay27.Application.Common;

namespace Quay27.Application.Reports;

public static class SalesByReturnsGridBuilder
{
    public static IReadOnlyList<SalesReportRowApiDto> Build(
        IReadOnlyList<SalesByReturnsReturnSnapshot> returns)
    {
        var returnsByDay = returns
            .GroupBy(x => VietnamDate.ToVietnamDate(x.CreatedAtUtc))
            .ToDictionary(g => g.Key, g => g.OrderBy(x => x.CreatedAtUtc).ToList());

        var days = returnsByDay.Keys.OrderBy(d => d).ToList();
        var rows = new List<SalesReportRowApiDto>();

        foreach (var day in days)
        {
            var dayReturns = returnsByDay[day];
            var returnValue = dayReturns.Sum(x => x.ReturnSubtotalAmount);
            var bucket = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            rows.Add(new SalesReportRowApiDto
            {
                RowKind = "group",
                BucketDate = bucket,
                TimeLabel = day.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                ReturnCount = dayReturns.Count,
                ReturnValue = returnValue,
            });

            foreach (var ret in dayReturns)
            {
                rows.Add(new SalesReportRowApiDto
                {
                    RowKind = "detail",
                    BucketDate = bucket,
                    Id = ret.Id,
                    Code = ret.Code,
                    OccurredAtUtc = ret.CreatedAtUtc,
                    CustomerName = ret.CustomerName,
                    ReturnValue = ret.ReturnSubtotalAmount,
                    TimeLabel = ret.Code,
                });
            }
        }

        return rows;
    }
}
