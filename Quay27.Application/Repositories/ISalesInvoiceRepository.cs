using Quay27.Application.Orders;
using Quay27.Application.Reports;
using Quay27.Domain.Entities;

namespace Quay27.Application.Repositories;

public interface ISalesInvoiceRepository
{
    Task<IReadOnlyList<SalesInvoiceListItemDto>> ListAsync(SalesInvoiceListQuery query,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<EndOfDaySalesRowDto>> ListForEndOfDayReportAsync(
        EndOfDayReportQuery query,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<EndOfDayProductRowDto>> ListForEndOfDayProductsAsync(
        EndOfDayReportQuery query,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<EndOfDaySalesSummaryRowDto> ValueRows, IReadOnlyList<EndOfDaySalesCountRowDto> CountRows)>
        GetSalesSummaryForEndOfDayAsync(
            EndOfDayReportQuery query,
            DateTime fromUtc,
            DateTime toUtc,
            CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SalesReportRowApiDto>> AggregateSalesByTimeAsync(
        EndOfDayReportQuery query,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SalesReportRowApiDto>> AggregateSalesByProfitAsync(
        EndOfDayReportQuery query,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SalesReportRowApiDto>> AggregateSalesByInvoiceDiscountAsync(
        EndOfDayReportQuery query,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SalesReportRowApiDto>> AggregateSalesByReturnsAsync(
        EndOfDayReportQuery query,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SalesReportRowApiDto>> AggregateSalesByStaffAsync(
        EndOfDayReportQuery query,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProductsReportRowApiDto>> AggregateProductsBySaleAsync(
        EndOfDayReportQuery query,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CustomersReportRowApiDto>> AggregateCustomersBySaleAsync(
        EndOfDayReportQuery query,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CustomersReportRowApiDto>> AggregateCustomersByProfitAsync(
        EndOfDayReportQuery query,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CustomersReportRowApiDto>> AggregateCustomersByDebtAsync(
        EndOfDayReportQuery query,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CustomersReportRowApiDto>> AggregateCustomersByGoodsAsync(
        EndOfDayReportQuery query,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default);

    Task<string> GenerateNextCodeAsync(CancellationToken cancellationToken = default);

    Task AddAsync(SalesInvoice entity, CancellationToken cancellationToken = default);

    Task<SalesInvoice?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<SalesInvoice?> GetByIdNoTrackingAsync(Guid id, CancellationToken cancellationToken = default);

    Task<SalesInvoiceDetailDto?> GetDetailAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SalesInvoiceCashbookRowDto>> ListCashbookEntriesAsync(Guid invoiceId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SalesInvoiceReturnRowDto>> ListReturnsAsync(Guid invoiceId,
        CancellationToken cancellationToken = default);
}
