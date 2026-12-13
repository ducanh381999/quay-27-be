using Quay27.Application.Abstractions;
using Quay27.Application.Reports;
using Quay27.Application.Repositories;

namespace Quay27.Infrastructure.Services;

public sealed class ReportsService : IReportsService
{
    private readonly ISalesInvoiceRepository _invoices;
    private readonly ICashbookRepository _cashbook;
    private readonly IPurchaseOrderService _purchaseOrders;
    private readonly IGoodsReceiptRepository _goodsReceipts;

    public ReportsService(
        ISalesInvoiceRepository invoices,
        ICashbookRepository cashbook,
        IPurchaseOrderService purchaseOrders,
        IGoodsReceiptRepository goodsReceipts)
    {
        _invoices = invoices;
        _cashbook = cashbook;
        _purchaseOrders = purchaseOrders;
        _goodsReceipts = goodsReceipts;
    }

    public async Task<ReportDataDto<EndOfDayUnifiedRowApiDto>> GetEndOfDayDataAsync(
        EndOfDayReportQuery query,
        CancellationToken cancellationToken = default)
    {
        query = Prepare(ReportConcernCatalog.EndOfDay, query);
        var range = ReportQueryMapper.ResolveRange(query);
        var concern = query.Concern.Trim().ToLowerInvariant();

        IReadOnlyList<EndOfDayUnifiedRowApiDto> rows;
        string title;
        string displayMode = query.DisplayMode;

        switch (concern)
        {
            case "cashflow":
                title = "Báo cáo cuối ngày về thu chi";
                if (IsHorizontal(query.DisplayMode))
                {
                    var detail = await _cashbook.ListForEndOfDayReportAsync(
                        query, range.FromUtc, range.ToUtc, cancellationToken);
                    rows = detail.Select(MapCashflowDetailRow).ToList();
                }
                else
                {
                    var agg = await _cashbook.AggregateForEndOfDayReportAsync(
                        query, range.FromUtc, range.ToUtc, cancellationToken);
                    rows = agg.Select(MapCashflowAggregateRow).ToList();
                }

                break;
            case "products":
                title = "Báo cáo cuối ngày về hàng hóa";
                var products = await _invoices.ListForEndOfDayProductsAsync(
                    query, range.FromUtc, range.ToUtc, cancellationToken);
                rows = products.Select(MapProductRow).ToList();
                break;
            case "summary":
                title = "Báo cáo cuối ngày tổng hợp";
                displayMode = "vertical";
                rows = await BuildSummaryGridRowsAsync(query, range, cancellationToken);
                break;
            default:
                title = "Báo cáo cuối ngày về bán hàng";
                var sales = await _invoices.ListForEndOfDayReportAsync(
                    query, range.FromUtc, range.ToUtc, cancellationToken);
                rows = EndOfDaySalesGridBuilder.Build(sales, vertical: !IsHorizontal(query.DisplayMode));
                break;
        }

        return new ReportDataDto<EndOfDayUnifiedRowApiDto>
        {
            Meta = BuildMeta(title, range.DateLabel, displayMode),
            Rows = rows,
        };
    }

    public Task<byte[]> ExportEndOfDayExcelAsync(EndOfDayReportQuery query, CancellationToken cancellationToken = default)
    {
        query = Prepare(ReportConcernCatalog.EndOfDay, query);
        var range = ReportQueryMapper.ResolveRange(query);
        return ExportEndOfDayExcelCoreAsync(query, range, cancellationToken);
    }

    public async Task<ReportDataDto<SalesReportRowApiDto>> GetSalesDataAsync(
        EndOfDayReportQuery query,
        CancellationToken cancellationToken = default)
    {
        query = Prepare(ReportConcernCatalog.Sales, query);
        var range = ReportQueryMapper.ResolveRange(query);
        var concern = query.Concern.Trim();

        IReadOnlyList<SalesReportRowApiDto> rows;
        string title;
        if (string.Equals(concern, "profit", StringComparison.OrdinalIgnoreCase))
        {
            rows = await _invoices.AggregateSalesByProfitAsync(query, range.FromUtc, range.ToUtc, cancellationToken);
            title = "Báo cáo lợi nhuận theo hóa đơn";
        }
        else if (string.Equals(concern, "invoiceDiscount", StringComparison.OrdinalIgnoreCase))
        {
            rows = await _invoices.AggregateSalesByInvoiceDiscountAsync(query, range.FromUtc, range.ToUtc, cancellationToken);
            title = "Báo cáo tổng hợp giảm giá hóa đơn";
        }
        else if (string.Equals(concern, "returns", StringComparison.OrdinalIgnoreCase))
        {
            rows = await _invoices.AggregateSalesByReturnsAsync(query, range.FromUtc, range.ToUtc, cancellationToken);
            title = "Báo cáo trả hàng theo hóa đơn";
        }
        else if (string.Equals(concern, "staff", StringComparison.OrdinalIgnoreCase))
        {
            rows = await _invoices.AggregateSalesByStaffAsync(query, range.FromUtc, range.ToUtc, cancellationToken);
            title = "Báo cáo bán hàng theo nhân viên";
        }
        else
        {
            rows = await _invoices.AggregateSalesByTimeAsync(query, range.FromUtc, range.ToUtc, cancellationToken);
            title = "Báo cáo bán hàng";
        }

        return new ReportDataDto<SalesReportRowApiDto>
        {
            Meta = BuildMeta(title, range.DateLabel, query.DisplayMode),
            Rows = rows,
        };
    }

    public async Task<byte[]> ExportSalesExcelAsync(EndOfDayReportQuery query, CancellationToken cancellationToken = default)
    {
        query = Prepare(ReportConcernCatalog.Sales, query);
        var data = await GetSalesDataAsync(query, cancellationToken);
        var groups = data.Rows.Where(r => string.Equals(r.RowKind, "group", StringComparison.OrdinalIgnoreCase)).ToList();
        var isProfit = string.Equals(query.Concern, "profit", StringComparison.OrdinalIgnoreCase);
        var isInvoiceDiscount = string.Equals(query.Concern, "invoiceDiscount", StringComparison.OrdinalIgnoreCase);
        var isReturns = string.Equals(query.Concern, "returns", StringComparison.OrdinalIgnoreCase);
        var isStaff = string.Equals(query.Concern, "staff", StringComparison.OrdinalIgnoreCase);

        if (isProfit)
        {
            var profitRows = groups.Select(r => (IReadOnlyList<object?>)new object?[]
            {
                r.TimeLabel,
                r.GoodsAmount ?? 0m,
                r.DiscountAmount ?? 0m,
                r.Revenue,
                r.TotalCostAmount ?? 0m,
                r.GrossProfit ?? 0m,
            }).ToList();
            return GenericListReportExcelFiller.Fill(
                ReportTemplatePaths.Resolve("SalesReport.xlsx"),
                data.Meta.Title,
                data.Meta,
                ["Thời gian", "Tổng tiền hàng", "Giảm giá", "Doanh thu", "Tổng giá vốn", "Lợi nhuận gộp"],
                profitRows);
        }

        if (isInvoiceDiscount)
        {
            var discountRows = groups.Select(r => (IReadOnlyList<object?>)new object?[]
            {
                r.TimeLabel,
                r.InvoiceCount ?? 0,
                r.GoodsAmount ?? 0m,
                r.DiscountAmount ?? 0m,
            }).ToList();
            return GenericListReportExcelFiller.Fill(
                ReportTemplatePaths.Resolve("SalesReport.xlsx"),
                data.Meta.Title,
                data.Meta,
                ["Thời gian", "Tổng hóa đơn", "Giá trị hóa đơn", "Giảm giá HĐ"],
                discountRows);
        }

        if (isReturns)
        {
            var returnRows = groups.Select(r => (IReadOnlyList<object?>)new object?[]
            {
                r.TimeLabel,
                r.ReturnCount ?? 0,
                r.ReturnValue,
            }).ToList();
            return GenericListReportExcelFiller.Fill(
                ReportTemplatePaths.Resolve("SalesReport.xlsx"),
                data.Meta.Title,
                data.Meta,
                ["Thời gian", "SL phiếu trả", "Giá trị trả"],
                returnRows);
        }

        if (isStaff)
        {
            var staffGroups = groups.Where(r => r.BucketDate is null).ToList();
            var staffRows = staffGroups.Select(r => (IReadOnlyList<object?>)new object?[]
            {
                r.SellerDisplayName ?? r.TimeLabel,
                r.Revenue,
                r.ReturnValue,
                r.NetRevenue,
            }).ToList();
            return GenericListReportExcelFiller.Fill(
                ReportTemplatePaths.Resolve("SalesReport.xlsx"),
                data.Meta.Title,
                data.Meta,
                ["Người bán", "Doanh thu", "Giá trị trả", "Doanh thu thuần"],
                staffRows);
        }

        var horizontal = IsHorizontal(query.DisplayMode);
        if (horizontal)
        {
            var rows = groups.Select(r => (IReadOnlyList<object?>)new object?[]
            {
                r.TimeLabel,
                r.InvoiceCount ?? 0,
                r.GoodsAmount ?? 0m,
                r.DiscountAmount ?? 0m,
                r.Revenue,
                r.ReturnCount ?? 0,
                r.ReturnValue,
                r.NetRevenue,
            }).ToList();
            return GenericListReportExcelFiller.Fill(
                ReportTemplatePaths.Resolve("SalesReport.xlsx"),
                data.Meta.Title,
                data.Meta,
                ["Thời gian", "SL đơn bán", "Tổng tiền hàng", "Giảm giá HĐ", "Doanh thu", "SL đơn trả", "Giá trị trả", "Doanh thu thuần"],
                rows);
        }

        var verticalRows = groups.Select(r => (IReadOnlyList<object?>)new object?[]
        {
            r.TimeLabel,
            r.Revenue,
            r.ReturnValue,
            r.NetRevenue,
        }).ToList();
        return GenericListReportExcelFiller.Fill(
            ReportTemplatePaths.Resolve("SalesReport.xlsx"),
            data.Meta.Title,
            data.Meta,
            ["Thời gian", "Doanh thu", "Giá trị trả", "Doanh thu thuần"],
            verticalRows);
    }

    public async Task<ReportDataDto<OrdersReportRowApiDto>> GetOrdersDataAsync(
        EndOfDayReportQuery query,
        CancellationToken cancellationToken = default)
    {
        query = Prepare(ReportConcernCatalog.Orders, query);
        var range = ReportQueryMapper.ResolveRange(query);
        var listQuery = ReportQueryMapper.ToPurchaseOrderListQuery(query, range.FromUtc, range.ToUtc);
        var items = await _purchaseOrders.ListAsync(listQuery, cancellationToken);
        return new ReportDataDto<OrdersReportRowApiDto>
        {
            Meta = BuildMeta("Báo cáo đặt hàng", range.DateLabel, query.DisplayMode),
            Rows = items.Select(x => new OrdersReportRowApiDto
            {
                Code = x.Code,
                CreatedAtUtc = x.CreatedAtUtc,
                CustomerName = x.CustomerName,
                Status = x.Status,
                AmountDue = x.AmountDue,
                AmountPaid = x.AmountPaid,
            }).ToList(),
        };
    }

    public async Task<byte[]> ExportOrdersExcelAsync(EndOfDayReportQuery query, CancellationToken cancellationToken = default)
    {
        query = Prepare(ReportConcernCatalog.Orders, query);
        var data = await GetOrdersDataAsync(query, cancellationToken);
        var rows = data.Rows.Select(r => (IReadOnlyList<object?>)new object?[]
        {
            r.Code,
            ToLocal(r.CreatedAtUtc),
            r.CustomerName ?? "",
            r.Status,
            r.AmountDue,
            r.AmountPaid,
        }).ToList();
        return GenericListReportExcelFiller.Fill(
            ReportTemplatePaths.Resolve("OrdersReport.xlsx"),
            data.Meta.Title,
            data.Meta,
            ["Mã đặt hàng", "Thời gian", "Khách hàng", "Trạng thái", "Phải thu", "Đã thu"],
            rows);
    }

    public async Task<ReportDataDto<ProductsReportRowApiDto>> GetProductsDataAsync(
        EndOfDayReportQuery query,
        CancellationToken cancellationToken = default)
    {
        query = Prepare(ReportConcernCatalog.Products, query);
        var range = ReportQueryMapper.ResolveRange(query);
        var rows = await _invoices.AggregateProductsBySaleAsync(query, range.FromUtc, range.ToUtc, cancellationToken);
        return new ReportDataDto<ProductsReportRowApiDto>
        {
            Meta = BuildMeta("Báo cáo hàng hóa", range.DateLabel, query.DisplayMode),
            Rows = rows,
        };
    }

    public async Task<byte[]> ExportProductsExcelAsync(EndOfDayReportQuery query, CancellationToken cancellationToken = default)
    {
        query = Prepare(ReportConcernCatalog.Products, query);
        var data = await GetProductsDataAsync(query, cancellationToken);
        var rows = data.Rows.Select(r => (IReadOnlyList<object?>)new object?[]
        {
            r.Code,
            r.Name,
            r.QtySold,
            r.QtyReturned,
            r.Revenue,
            r.ReturnValue,
            r.NetRevenue,
        }).ToList();
        return GenericListReportExcelFiller.Fill(
            ReportTemplatePaths.Resolve("ProductsReport.xlsx"),
            data.Meta.Title,
            data.Meta,
            ["Mã hàng", "Tên hàng", "SL bán", "SL trả", "Doanh thu", "Giá trị trả", "Doanh thu thuần"],
            rows);
    }

    public async Task<ReportDataDto<CustomersReportRowApiDto>> GetCustomersDataAsync(
        EndOfDayReportQuery query,
        CancellationToken cancellationToken = default)
    {
        query = Prepare(ReportConcernCatalog.Customers, query);
        var range = ReportQueryMapper.ResolveRange(query);
        var concern = query.Concern.Trim();
        IReadOnlyList<CustomersReportRowApiDto> rows;
        string title;
        if (string.Equals(concern, "profit", StringComparison.OrdinalIgnoreCase))
        {
            rows = await _invoices.AggregateCustomersByProfitAsync(query, range.FromUtc, range.ToUtc, cancellationToken);
            title = "Báo cáo lợi nhuận theo khách hàng";
        }
        else if (string.Equals(concern, "debt", StringComparison.OrdinalIgnoreCase))
        {
            rows = await _invoices.AggregateCustomersByDebtAsync(query, range.FromUtc, range.ToUtc, cancellationToken);
            title = "Báo cáo công nợ theo khách hàng";
        }
        else if (string.Equals(concern, "goodsByCustomer", StringComparison.OrdinalIgnoreCase))
        {
            rows = await _invoices.AggregateCustomersByGoodsAsync(query, range.FromUtc, range.ToUtc, cancellationToken);
            title = "Báo cáo hàng bán theo khách";
        }
        else
        {
            rows = await _invoices.AggregateCustomersBySaleAsync(query, range.FromUtc, range.ToUtc, cancellationToken);
            title = "Báo cáo bán hàng theo khách hàng";
        }

        return new ReportDataDto<CustomersReportRowApiDto>
        {
            Meta = BuildMeta(title, range.DateLabel, query.DisplayMode),
            Rows = rows,
        };
    }

    public async Task<byte[]> ExportCustomersExcelAsync(EndOfDayReportQuery query, CancellationToken cancellationToken = default)
    {
        query = Prepare(ReportConcernCatalog.Customers, query);
        var data = await GetCustomersDataAsync(query, cancellationToken);
        var groups = data.Rows
            .Where(r => string.Equals(r.RowKind, "group", StringComparison.OrdinalIgnoreCase))
            .ToList();
        var isProfit = string.Equals(query.Concern, "profit", StringComparison.OrdinalIgnoreCase);
        var isDebt = string.Equals(query.Concern, "debt", StringComparison.OrdinalIgnoreCase);
        var isGoods = string.Equals(query.Concern, "goodsByCustomer", StringComparison.OrdinalIgnoreCase);

        if (isGoods)
        {
            var goodsRows = groups.Select(r => (IReadOnlyList<object?>)new object?[]
            {
                r.CustomerCode,
                r.CustomerName,
                r.QtySold ?? r.Quantity ?? 0,
                r.Revenue,
                r.QtyReturned ?? 0,
                r.ReturnValue,
                r.NetRevenue,
            }).ToList();
            return GenericListReportExcelFiller.Fill(
                ReportTemplatePaths.Resolve("CustomersReport.xlsx"),
                data.Meta.Title,
                data.Meta,
                ["Mã KH", "Khách hàng", "SL mua", "Doanh thu", "SL Trả", "Giá trị trả", "Doanh thu thuần"],
                goodsRows);
        }

        if (isDebt)
        {
            var debtRows = groups.Select(r => (IReadOnlyList<object?>)new object?[]
            {
                r.CustomerCode,
                r.CustomerName,
                r.OpeningDebt ?? 0m,
                r.DebitAmount ?? 0m,
                r.CreditAmount ?? 0m,
                r.ClosingDebt ?? 0m,
            }).ToList();
            return GenericListReportExcelFiller.Fill(
                ReportTemplatePaths.Resolve("CustomersReport.xlsx"),
                data.Meta.Title,
                data.Meta,
                ["Mã KH", "Khách hàng", "Nợ đầu kỳ", "Ghi nợ", "Ghi có", "Nợ cuối kỳ"],
                debtRows);
        }

        if (isProfit)
        {
            var profitRows = groups.Select(r => (IReadOnlyList<object?>)new object?[]
            {
                r.CustomerName,
                r.GoodsAmount ?? 0m,
                r.DiscountAmount ?? 0m,
                r.Revenue,
                r.ReturnValue,
                r.NetRevenue,
                r.TotalCostAmount ?? 0m,
                r.GrossProfit ?? 0m,
            }).ToList();
            return GenericListReportExcelFiller.Fill(
                ReportTemplatePaths.Resolve("CustomersReport.xlsx"),
                data.Meta.Title,
                data.Meta,
                ["Khách hàng", "Tổng tiền hàng", "Giảm giá HĐ", "Doanh thu", "Giá trị trả", "Doanh thu thuần", "Tổng giá vốn", "Lợi nhuận gộp"],
                profitRows);
        }

        var horizontal = IsHorizontal(query.DisplayMode);

        if (horizontal)
        {
            var rows = groups.Select(r => (IReadOnlyList<object?>)new object?[]
            {
                r.CustomerCode,
                r.CustomerName,
                r.InvoiceCount ?? 0,
                r.GoodsAmount ?? 0m,
                r.DiscountAmount ?? 0m,
                r.Revenue,
                r.ReturnCount ?? 0,
                r.ReturnValue,
                r.NetRevenue,
            }).ToList();
            return GenericListReportExcelFiller.Fill(
                ReportTemplatePaths.Resolve("CustomersReport.xlsx"),
                data.Meta.Title,
                data.Meta,
                ["Mã KH", "Khách hàng", "SL đơn bán", "Tổng tiền hàng", "Giảm giá HĐ", "Doanh thu", "SL đơn trả", "Giá trị trả", "Doanh thu thuần"],
                rows);
        }

        var verticalRows = groups.Select(r => (IReadOnlyList<object?>)new object?[]
        {
            r.CustomerCode,
            r.CustomerName,
            r.Revenue,
            r.ReturnValue,
            r.NetRevenue,
        }).ToList();
        return GenericListReportExcelFiller.Fill(
            ReportTemplatePaths.Resolve("CustomersReport.xlsx"),
            data.Meta.Title,
            data.Meta,
            ["Mã KH", "Khách hàng", "Doanh thu", "Giá trị trả", "Doanh thu thuần"],
            verticalRows);
    }

    public async Task<ReportDataDto<SuppliersReportRowApiDto>> GetSuppliersDataAsync(
        EndOfDayReportQuery query,
        CancellationToken cancellationToken = default)
    {
        query = Prepare(ReportConcernCatalog.Suppliers, query);
        var range = ReportQueryMapper.ResolveRange(query);
        var rows = await _goodsReceipts.AggregatePurchaseBySupplierAsync(
            range.FromUtc,
            range.ToUtc,
            query.CustomerSearch,
            cancellationToken);
        return new ReportDataDto<SuppliersReportRowApiDto>
        {
            Meta = BuildMeta("Báo cáo nhà cung cấp", range.DateLabel, query.DisplayMode),
            Rows = rows,
        };
    }

    public async Task<byte[]> ExportSuppliersExcelAsync(EndOfDayReportQuery query, CancellationToken cancellationToken = default)
    {
        query = Prepare(ReportConcernCatalog.Suppliers, query);
        var data = await GetSuppliersDataAsync(query, cancellationToken);
        var rows = data.Rows.Select(r => (IReadOnlyList<object?>)new object?[]
        {
            r.Code,
            r.Name,
            r.PurchaseValue,
            r.ReturnValue,
            r.NetValue,
        }).ToList();
        return GenericListReportExcelFiller.Fill(
            ReportTemplatePaths.Resolve("SuppliersReport.xlsx"),
            data.Meta.Title,
            data.Meta,
            ["Mã NCC", "Tên NCC", "Giá trị nhập", "Giá trị trả", "Giá trị thuần"],
            rows);
    }

    private async Task<byte[]> ExportEndOfDayExcelCoreAsync(
        EndOfDayReportQuery query,
        (DateTime FromUtc, DateTime ToUtc, string DateLabel) range,
        CancellationToken cancellationToken)
    {
        var concern = query.Concern.Trim().ToLowerInvariant();

        return concern switch
        {
            "cashflow" => await ExportCashflowExcelAsync(query, range, cancellationToken),
            "products" => await ExportProductsExcelAsync(query, range, cancellationToken),
            "summary" => await ExportSummaryExcelAsync(query, range, cancellationToken),
            _ => await ExportSalesExcelAsync(query, range, cancellationToken),
        };
    }

    private async Task<byte[]> ExportSalesExcelAsync(
        EndOfDayReportQuery query,
        (DateTime FromUtc, DateTime ToUtc, string DateLabel) range,
        CancellationToken cancellationToken)
    {
        var rows = await _invoices.ListForEndOfDayReportAsync(query, range.FromUtc, range.ToUtc, cancellationToken);
        var isHorizontal = IsHorizontal(query.DisplayMode);
        var templateName = isHorizontal ? "EndOfDayDocumentLC.xlsx" : "EndOfDayDocument.xlsx";
        var templatePath = ResolveTemplate(templateName);

        return isHorizontal
            ? EndOfDayExcelTemplateFiller.FillHorizontal(templatePath, query, rows, range)
            : EndOfDayExcelTemplateFiller.FillVertical(templatePath, query, rows, range);
    }

    private async Task<byte[]> ExportCashflowExcelAsync(
        EndOfDayReportQuery query,
        (DateTime FromUtc, DateTime ToUtc, string DateLabel) range,
        CancellationToken cancellationToken)
    {
        if (IsHorizontal(query.DisplayMode))
        {
            var rows = await _cashbook.ListForEndOfDayReportAsync(
                query, range.FromUtc, range.ToUtc, cancellationToken);
            var templatePath = ResolveTemplate("EndOfDayCashFlowLC.xlsx");
            return EndOfDayCashFlowExcelTemplateFiller.FillHorizontal(templatePath, rows, range);
        }

        var agg = await _cashbook.AggregateForEndOfDayReportAsync(
            query, range.FromUtc, range.ToUtc, cancellationToken);
        var verticalPath = ResolveTemplate("EndOfDayCashFlow.xlsx");
        return EndOfDayCashFlowExcelTemplateFiller.FillVerticalCashflow(
            verticalPath, agg, range, "Báo cáo cuối ngày về thu chi");
    }

    private async Task<byte[]> ExportProductsExcelAsync(
        EndOfDayReportQuery query,
        (DateTime FromUtc, DateTime ToUtc, string DateLabel) range,
        CancellationToken cancellationToken)
    {
        var rows = await _invoices.ListForEndOfDayProductsAsync(
            query, range.FromUtc, range.ToUtc, cancellationToken);
        var isHorizontal = IsHorizontal(query.DisplayMode);
        var templateName = isHorizontal ? "EndOfDayProductLC.xlsx" : "EndOfDayProduct.xlsx";
        var templatePath = ResolveTemplate(templateName);

        return isHorizontal
            ? EndOfDayProductExcelTemplateFiller.FillHorizontal(templatePath, rows, range)
            : EndOfDayProductExcelTemplateFiller.FillVertical(templatePath, rows, range);
    }

    private async Task<byte[]> ExportSummaryExcelAsync(
        EndOfDayReportQuery query,
        (DateTime FromUtc, DateTime ToUtc, string DateLabel) range,
        CancellationToken cancellationToken)
    {
        var summary = await BuildSummaryDtoAsync(query, range, cancellationToken);
        var templatePath = ResolveTemplate("EndOfDayCashFlow.xlsx");
        return EndOfDayCashFlowExcelTemplateFiller.FillSummary(templatePath, summary, range);
    }

    private async Task<EndOfDaySummaryDto> BuildSummaryDtoAsync(
        EndOfDayReportQuery query,
        (DateTime FromUtc, DateTime ToUtc, string DateLabel) range,
        CancellationToken cancellationToken)
    {
        var summaryQuery = query with
        {
            CustomerSearch = null,
            PaymentMethod = null,
            SaleChannelId = null,
            ProductSearch = null,
            ProductType = null,
            ProductGroupId = null,
            GroupSameProducts = false,
        };

        var cashflow = await _cashbook.AggregateForEndOfDayReportAsync(
            summaryQuery, range.FromUtc, range.ToUtc, cancellationToken);
        var (valueRows, countRows) = await _invoices.GetSalesSummaryForEndOfDayAsync(
            summaryQuery, range.FromUtc, range.ToUtc, cancellationToken);

        return new EndOfDaySummaryDto
        {
            CashflowRows = cashflow,
            SalesValueRows = valueRows,
            SalesCountRows = countRows,
        };
    }

    private async Task<IReadOnlyList<EndOfDayUnifiedRowApiDto>> BuildSummaryGridRowsAsync(
        EndOfDayReportQuery query,
        (DateTime FromUtc, DateTime ToUtc, string DateLabel) range,
        CancellationToken cancellationToken)
    {
        var summary = await BuildSummaryDtoAsync(query, range, cancellationToken);
        var rows = new List<EndOfDayUnifiedRowApiDto>();

        foreach (var row in summary.CashflowRows)
            rows.Add(MapCashflowAggregateRow(row));

        foreach (var row in summary.SalesValueRows)
        {
            rows.Add(new EndOfDayUnifiedRowApiDto
            {
                Label = row.Label,
                Value = row.Value,
                CashAmount = row.CashAmount,
                TransferAmount = row.TransferAmount,
                CardAmount = row.CardAmount,
            });
        }

        foreach (var row in summary.SalesCountRows)
        {
            rows.Add(new EndOfDayUnifiedRowApiDto
            {
                Label = row.Label,
                TransactionCount = row.TransactionCount,
                CashAmount = row.CashAmount,
                TransferAmount = row.TransferAmount,
            });
        }

        return rows;
    }

    private static string ResolveTemplate(string templateName)
    {
        var templatePath = ReportTemplatePaths.Resolve(templateName);
        if (!File.Exists(templatePath))
            throw new FileNotFoundException($"Không tìm thấy template báo cáo: {templateName}", templatePath);
        return templatePath;
    }

    private static bool IsHorizontal(string displayMode) =>
        string.Equals(displayMode, "horizontal", StringComparison.OrdinalIgnoreCase);

    private static EndOfDayReportQuery Prepare(string reportId, EndOfDayReportQuery query)
    {
        ReportQueryValidator.ValidateCommon(query);
        var concern = ReportConcernCatalog.NormalizeConcern(reportId, query.Concern);
        return query with { Concern = concern };
    }

    private static ReportMetaDto BuildMeta(string title, string dateLabel, string displayMode) =>
        new()
        {
            Title = title,
            DateLabel = dateLabel,
            BranchLabel = "Chi nhánh trung tâm",
            GeneratedAtLocal = DateTime.Now,
            DisplayMode = displayMode,
        };

    private static EndOfDayUnifiedRowApiDto MapCashflowDetailRow(EndOfDayCashflowRowDto row) =>
        new()
        {
            Code = row.Code,
            OccurredAtUtc = row.OccurredAtUtc,
            CategoryName = row.CategoryName,
            SellerDisplayName = row.StaffDisplayName,
            CounterpartyName = row.CounterpartyName,
            EntryType = row.EntryType == "Receipt" ? "Thu" : "Chi",
            Amount = row.Amount,
            SourceCode = row.SourceCode,
        };

    private static EndOfDayUnifiedRowApiDto MapCashflowAggregateRow(EndOfDayCashflowAggregateRowDto row) =>
        new()
        {
            Label = row.Label,
            CashAmount = row.CashAmount,
            TransferAmount = row.TransferAmount,
            CardAmount = row.CardAmount,
        };

    private static EndOfDayUnifiedRowApiDto MapProductRow(EndOfDayProductRowDto row) =>
        new()
        {
            ProductCode = row.ProductCode,
            ProductName = row.ProductName,
            Quantity = row.SoldQuantity,
            ReturnQuantity = row.ReturnQuantity,
            SubtotalAmount = row.Revenue,
            ReturnValue = row.ReturnValue,
            NetRevenue = row.NetRevenue,
            ListPrice = row.ListPrice,
            Variance = row.Variance,
        };

    private static DateTime ToLocal(DateTime utc) =>
        utc.Kind == DateTimeKind.Utc ? utc.ToLocalTime() : utc;
}
