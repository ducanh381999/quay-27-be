using Quay27.Application.Purchasing;
using Quay27.Application.Reports;
using Quay27.Domain.Entities;

namespace Quay27.Application.Repositories;

public interface IGoodsReceiptRepository
{
    Task AddAsync(GoodsReceipt entity, CancellationToken cancellationToken = default);
    Task<GoodsReceipt?> GetTrackedAsync(Guid id, CancellationToken cancellationToken = default);
    Task<GoodsReceipt?> GetProjectedAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GoodsReceiptListItemDto>> ListAsync(ReceiptListQuery query, CancellationToken cancellationToken = default);
    Task<string> GenerateNextCodeAsync(CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GoodsReceiptSupplierPaymentCashbookRowDto>> ListSupplierPaymentCashbookRowsAsync(
        Guid goodsReceiptId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SuppliersReportRowApiDto>> AggregatePurchaseBySupplierAsync(
        DateTime fromUtc,
        DateTime toUtc,
        string? supplierSearch,
        CancellationToken cancellationToken = default);
}
