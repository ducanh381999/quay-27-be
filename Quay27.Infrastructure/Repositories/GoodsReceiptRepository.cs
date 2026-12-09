using Microsoft.EntityFrameworkCore;
using Quay27.Application.Purchasing;
using Quay27.Application.Reports;
using Quay27.Application.Repositories;
using Quay27.Domain.Entities;
using Quay27.Infrastructure.Persistence;

namespace Quay27.Infrastructure.Repositories;

public class GoodsReceiptRepository : IGoodsReceiptRepository
{
    private readonly ApplicationDbContext _db;

    public GoodsReceiptRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task AddAsync(GoodsReceipt entity, CancellationToken cancellationToken = default) =>
        _db.GoodsReceipts.AddAsync(entity, cancellationToken).AsTask();

    public Task<GoodsReceipt?> GetTrackedAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.GoodsReceipts
            .Include(x => x.Lines)
            .Include(x => x.PaymentAllocations)
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);

    public Task<GoodsReceipt?> GetProjectedAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.GoodsReceipts
            .AsNoTracking()
            .Include(x => x.Supplier)
            .Include(x => x.Lines)
            .Include(x => x.PaymentAllocations)
            .ThenInclude(x => x.ReceivingAccount)
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);

    public async Task<IReadOnlyList<GoodsReceiptListItemDto>> ListAsync(
        ReceiptListQuery query,
        CancellationToken cancellationToken = default)
    {
        var q = _db.GoodsReceipts
            .AsNoTracking()
            .Include(x => x.Supplier)
            .Where(x => !x.IsDeleted);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            q = q.Where(x =>
                x.Code.Contains(search) ||
                (x.Supplier != null && (x.Supplier.Code.Contains(search) || x.Supplier.Name.Contains(search))));
        }

        if (query.Statuses is { Count: > 0 })
        {
            q = q.Where(x => query.Statuses.Contains(x.Status));
        }

        if (query.From.HasValue) q = q.Where(x => x.ReceiptDate >= query.From.Value);
        if (query.To.HasValue) q = q.Where(x => x.ReceiptDate <= query.To.Value);
        if (query.SupplierId.HasValue) q = q.Where(x => x.SupplierId == query.SupplierId.Value);
        if (query.OutstandingDebtOnly) q = q.Where(x => x.SupplierDebtDelta > 0.0001m);

        return await q
            .OrderByDescending(x => x.ReceiptDate)
            .Select(x => new GoodsReceiptListItemDto(
                x.Id,
                x.Code,
                x.ReceiptDate,
                x.Supplier != null ? x.Supplier.Code : null,
                x.Supplier != null ? x.Supplier.Name : null,
                x.SupplierDebtDelta,
                x.Status))
            .ToListAsync(cancellationToken);
    }

    public async Task<string> GenerateNextCodeAsync(CancellationToken cancellationToken = default)
    {
        const string prefix = "PN";
        var maxCode = await _db.GoodsReceipts
            .AsNoTracking()
            .Where(x => x.Code.StartsWith(prefix))
            .Select(x => x.Code)
            .OrderByDescending(x => x)
            .FirstOrDefaultAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(maxCode) || maxCode.Length <= prefix.Length || !int.TryParse(maxCode[prefix.Length..], out var number))
        {
            return "PN000001";
        }

        return $"{prefix}{(number + 1).ToString().PadLeft(6, '0')}";
    }

    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.GoodsReceipts.AsNoTracking().AnyAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);

    public async Task<IReadOnlyList<GoodsReceiptSupplierPaymentCashbookRowDto>> ListSupplierPaymentCashbookRowsAsync(
        Guid goodsReceiptId,
        CancellationToken cancellationToken = default)
    {
        const string supplierPaymentAllocationSourceKind = "SupplierPaymentAllocation";
        return await (
            from a in _db.SupplierPaymentAllocations.AsNoTracking()
            where a.GoodsReceiptId == goodsReceiptId
            join e in _db.CashbookEntries.AsNoTracking() on a.Id equals e.SourceId
            where e.SourceKind == supplierPaymentAllocationSourceKind
            orderby e.OccurredAtUtc descending
            join u in _db.Users.AsNoTracking() on e.CreatedByUserId equals u.Id into ug
            from u in ug.DefaultIfEmpty()
            select new GoodsReceiptSupplierPaymentCashbookRowDto(
                e.Id,
                e.Code,
                e.OccurredAtUtc,
                u != null ? (string.IsNullOrWhiteSpace(u.FullName) ? u.Username : u.FullName) : null,
                e.FundType,
                e.Status,
                e.Amount))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SuppliersReportRowApiDto>> AggregatePurchaseBySupplierAsync(
        DateTime fromUtc,
        DateTime toUtc,
        string? supplierSearch,
        CancellationToken cancellationToken = default)
    {
        var receiptsQ = _db.GoodsReceipts.AsNoTracking()
            .Where(x => !x.IsDeleted
                        && x.Status != "draft"
                        && x.Status != "cancelled"
                        && x.ReceiptDate >= fromUtc
                        && x.ReceiptDate <= toUtc
                        && x.SupplierId != null);

        var returnsQ = _db.ReturnReceipts.AsNoTracking()
            .Where(x => !x.IsDeleted
                        && x.Status != "draft"
                        && x.Status != "cancelled"
                        && x.ReturnDate >= fromUtc
                        && x.ReturnDate <= toUtc
                        && x.SupplierId != null);

        if (!string.IsNullOrWhiteSpace(supplierSearch))
        {
            var s = supplierSearch.Trim();
            receiptsQ = receiptsQ.Where(x =>
                x.Supplier != null && (x.Supplier.Code.Contains(s) || x.Supplier.Name.Contains(s)));
            returnsQ = returnsQ.Where(x =>
                x.Supplier != null && (x.Supplier.Code.Contains(s) || x.Supplier.Name.Contains(s)));
        }

        var purchases = await receiptsQ
            .Select(x => new
            {
                SupplierId = x.SupplierId!.Value,
                Code = x.Supplier!.Code,
                Name = x.Supplier!.Name,
                Value = x.Total,
            })
            .ToListAsync(cancellationToken);

        var returns = await returnsQ
            .Select(x => new
            {
                SupplierId = x.SupplierId!.Value,
                Code = x.Supplier!.Code,
                Name = x.Supplier!.Name,
                Value = x.Total,
            })
            .ToListAsync(cancellationToken);

        var purchaseBySupplier = purchases
            .GroupBy(x => x.SupplierId)
            .ToDictionary(g => g.Key, g => (Code: g.First().Code, Name: g.First().Name, Value: g.Sum(x => x.Value)));

        var returnBySupplier = returns
            .GroupBy(x => x.SupplierId)
            .ToDictionary(g => g.Key, g => (Code: g.First().Code, Name: g.First().Name, Value: g.Sum(x => x.Value)));

        return purchaseBySupplier.Keys.Union(returnBySupplier.Keys)
            .Select(id =>
            {
                purchaseBySupplier.TryGetValue(id, out var buy);
                returnBySupplier.TryGetValue(id, out var ret);
                var code = !string.IsNullOrWhiteSpace(buy.Code) ? buy.Code : ret.Code;
                var name = !string.IsNullOrWhiteSpace(buy.Name) ? buy.Name : ret.Name;
                return new SuppliersReportRowApiDto
                {
                    Code = code ?? "",
                    Name = name ?? "",
                    PurchaseValue = buy.Value,
                    ReturnValue = ret.Value,
                    NetValue = buy.Value - ret.Value,
                };
            })
            .OrderByDescending(x => x.NetValue)
            .ThenBy(x => x.Code)
            .ToList();
    }
}
