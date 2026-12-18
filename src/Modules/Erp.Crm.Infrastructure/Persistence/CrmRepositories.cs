using Erp.Application;
using Erp.Domain.Entities;
using Erp.Infrastructure.Persistence;
using Erp.Modules.Crm.Application;
using Microsoft.EntityFrameworkCore;

namespace Erp.Modules.Crm.Infrastructure.Persistence;

public sealed class CrmCustomerRepository : RepositoryBase<CrmCustomer>, ICrmCustomerRepository
{
    public CrmCustomerRepository(ErpDbContext db) : base(db) { }
    public async Task<CrmCustomer?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == id, ct);
    public async Task<CrmCustomer?> GetByCodeAsync(Guid tenantId, string code, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Code == code, ct);
    public async Task<IReadOnlyList<CrmCustomer>> ListAsync(Guid tenantId, string? search = null, bool includeInactive = true, CancellationToken ct = default)
    {
        var q = Set.IgnoreQueryFilters().Where(x => x.TenantId == tenantId);
        if (!includeInactive) q = q.Where(x => x.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            q = q.Where(x => x.Code.Contains(term) || x.Name.Contains(term) || (x.ContactName != null && x.ContactName.Contains(term)) || (x.Email != null && x.Email.Contains(term)) || (x.City != null && x.City.Contains(term)));
        }
        return await q.OrderBy(x => x.Name).ToListAsync(ct);
    }
    public async Task<bool> IsReferencedByDealAsync(Guid tenantId, Guid customerId, CancellationToken ct = default)
        => await Db.CrmDeals.IgnoreQueryFilters().AnyAsync(x => x.TenantId == tenantId && x.CustomerId == customerId, ct);
    public Task DeleteAsync(CrmCustomer entity, CancellationToken ct = default) { Db.CrmCustomers.Remove(entity); return Task.CompletedTask; }
}

public sealed class CrmProductRepository : RepositoryBase<CrmProduct>, ICrmProductRepository
{
    public CrmProductRepository(ErpDbContext db) : base(db) { }
    public async Task<CrmProduct?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == id, ct);
    public async Task<CrmProduct?> GetByCodeAsync(Guid tenantId, string code, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Code == code, ct);
    public async Task<IReadOnlyList<CrmProduct>> ListAsync(Guid tenantId, string? search = null, Guid? priceListId = null, bool includeInactive = true, CancellationToken ct = default)
    {
        var q = Set.IgnoreQueryFilters().Where(x => x.TenantId == tenantId);
        if (!includeInactive) q = q.Where(x => x.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            q = q.Where(x => x.Code.Contains(term) || x.Name.Contains(term));
        }
        if (priceListId.HasValue)
        {
            var plId = priceListId.Value;
            q = q.Where(p => Db.CrmPriceListItems.IgnoreQueryFilters().Any(i => i.TenantId == tenantId && i.ProductId == p.Id && i.PriceListId == plId && i.IsActive));
        }
        return await q.OrderBy(x => x.Name).ToListAsync(ct);
    }
    public async Task<bool> IsReferencedByQuotationAsync(Guid tenantId, Guid productId, CancellationToken ct = default)
        => await Db.CrmQuotationLines.IgnoreQueryFilters().AnyAsync(x => x.TenantId == tenantId && x.ProductId == productId, ct);
    public Task DeleteAsync(CrmProduct entity, CancellationToken ct = default) { Db.CrmProducts.Remove(entity); return Task.CompletedTask; }
}

public sealed class CrmPriceListRepository : RepositoryBase<CrmPriceList>, ICrmPriceListRepository
{
    public CrmPriceListRepository(ErpDbContext db) : base(db) { }
    public async Task<CrmPriceList?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == id, ct);
    public async Task<CrmPriceList?> GetByCodeAsync(Guid tenantId, string code, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Code == code, ct);
    public async Task<IReadOnlyList<CrmPriceList>> ListAsync(Guid tenantId, string? search = null, bool includeInactive = true, CancellationToken ct = default)
    {
        var q = Set.IgnoreQueryFilters().Where(x => x.TenantId == tenantId);
        if (!includeInactive) q = q.Where(x => x.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            q = q.Where(x => x.Code.Contains(term) || x.Name.Contains(term));
        }
        return await q.OrderBy(x => x.Name).ToListAsync(ct);
    }
    public async Task<IReadOnlyList<CrmPriceListItem>> ListItemsAsync(Guid tenantId, Guid? priceListId = null, Guid? productId = null, bool includeInactive = true, CancellationToken ct = default)
    {
        var q = Db.CrmPriceListItems.IgnoreQueryFilters().Where(x => x.TenantId == tenantId);
        if (priceListId.HasValue) q = q.Where(x => x.PriceListId == priceListId.Value);
        if (productId.HasValue) q = q.Where(x => x.ProductId == productId.Value);
        if (!includeInactive) q = q.Where(x => x.IsActive);
        return await q.OrderBy(x => x.PriceListId).ThenBy(x => x.Version).ThenBy(x => x.ProductId).ToListAsync(ct);
    }
    public async Task<CrmPriceListItem?> GetItemAsync(Guid tenantId, Guid id, CancellationToken ct = default)
        => await Db.CrmPriceListItems.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == id, ct);
    public async Task<CrmPriceListItem?> FindCurrentItemAsync(Guid tenantId, Guid productId, Guid? priceListId = null, int? version = null, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var q = from i in Db.CrmPriceListItems.IgnoreQueryFilters()
                join p in Db.CrmPriceLists.IgnoreQueryFilters() on i.PriceListId equals p.Id
                where i.TenantId == tenantId && p.TenantId == tenantId && i.ProductId == productId && i.IsActive && p.IsActive
                    && (i.EffectiveFromUtc == null || i.EffectiveFromUtc <= now)
                    && (i.EffectiveToUtc == null || i.EffectiveToUtc >= now)
                select i;
        if (priceListId.HasValue) q = q.Where(x => x.PriceListId == priceListId.Value);
        if (version.HasValue) q = q.Where(x => x.Version == version.Value);
        return await q.OrderByDescending(x => x.Version).ThenByDescending(x => x.CreatedAtUtc).FirstOrDefaultAsync(ct);
    }
    public async Task<CrmPriceListItem?> GetItemByVersionAsync(Guid tenantId, Guid priceListId, int version, Guid productId, CancellationToken ct = default)
        => await Db.CrmPriceListItems.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.PriceListId == priceListId && x.Version == version && x.ProductId == productId, ct);
    public Task DeleteAsync(CrmPriceList entity, CancellationToken ct = default) { Db.CrmPriceLists.Remove(entity); return Task.CompletedTask; }
    public async Task AddItemAsync(CrmPriceListItem entity, CancellationToken ct = default) => await Db.CrmPriceListItems.AddAsync(entity, ct);
    public Task UpdateItemAsync(CrmPriceListItem entity, CancellationToken ct = default) { Db.CrmPriceListItems.Update(entity); return Task.CompletedTask; }
    public Task DeleteItemAsync(CrmPriceListItem entity, CancellationToken ct = default) { Db.CrmPriceListItems.Remove(entity); return Task.CompletedTask; }
}

public sealed class CrmSalespersonRepository : RepositoryBase<CrmSalesperson>, ICrmSalespersonRepository
{
    public CrmSalespersonRepository(ErpDbContext db) : base(db) { }
    public async Task<CrmSalesperson?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == id, ct);
    public async Task<CrmSalesperson?> GetByCodeAsync(Guid tenantId, string code, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Code == code, ct);
    public async Task<CrmSalesperson?> GetByUserIdAsync(Guid tenantId, Guid userId, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().Where(x => x.TenantId == tenantId && (x.UserId == userId || x.MembershipId != null && Db.TenantMemberships.IgnoreQueryFilters().Any(m => m.Id == x.MembershipId && m.TenantId == tenantId && m.UserId == userId))).OrderByDescending(x => x.IsActive).FirstOrDefaultAsync(ct);
    public async Task<CrmSalesperson?> GetByMembershipIdAsync(Guid tenantId, Guid membershipId, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.MembershipId == membershipId, ct);
    public async Task<IReadOnlyList<CrmSalesperson>> ListAsync(Guid tenantId, string? search = null, bool includeInactive = true, CancellationToken ct = default)
    {
        var q = Set.IgnoreQueryFilters().Where(x => x.TenantId == tenantId);
        if (!includeInactive) q = q.Where(x => x.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            q = q.Where(x => x.Code.Contains(term) || x.DisplayName.Contains(term) || (x.EmployeeReference != null && x.EmployeeReference.Contains(term)));
        }
        return await q.OrderBy(x => x.DisplayName).ToListAsync(ct);
    }
    public async Task<bool> IsReferencedByDealAsync(Guid tenantId, Guid salespersonId, CancellationToken ct = default)
        => await Db.CrmDeals.IgnoreQueryFilters().AnyAsync(x => x.TenantId == tenantId && x.OwnerSalespersonId == salespersonId, ct);
    public Task DeleteAsync(CrmSalesperson entity, CancellationToken ct = default) { Db.CrmSalespeople.Remove(entity); return Task.CompletedTask; }
}

public sealed class CrmDealRepository : RepositoryBase<CrmDeal>, ICrmDealRepository
{
    public CrmDealRepository(ErpDbContext db) : base(db) { }
    public async Task<CrmDeal?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == id, ct);
    public async Task<CrmDeal?> GetByIdForUpdateAsync(Guid tenantId, Guid id, CancellationToken ct = default)
        => await Set.FromSqlInterpolated($"SELECT * FROM dbo.CrmDeals WITH (UPDLOCK, ROWLOCK) WHERE Id = {id} AND TenantId = {tenantId}").IgnoreQueryFilters().FirstOrDefaultAsync(ct);
    public async Task<CrmDeal?> GetByNumberAsync(Guid tenantId, string dealNumber, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.DealNumber == dealNumber, ct);
    public async Task<PagedResult<CrmDeal>> ListPagedAsync(Guid tenantId, int page, int pageSize, string? stage, Guid? customerId, string? search, string? sortBy, string? sortDir, Guid? ownerSalespersonId, CancellationToken ct = default)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 200);
        var q = Set.IgnoreQueryFilters().Where(x => x.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(stage)) q = q.Where(x => x.Stage == stage);
        if (customerId.HasValue) q = q.Where(x => x.CustomerId == customerId.Value);
        if (ownerSalespersonId.HasValue) q = q.Where(x => x.OwnerSalespersonId == ownerSalespersonId.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            q = q.Where(x => x.DealNumber.Contains(term) || (x.Title != null && x.Title.Contains(term)) ||
                Db.CrmCustomers.IgnoreQueryFilters().Any(c => c.TenantId == tenantId && c.Id == x.CustomerId && (c.Name.Contains(term) || c.Code.Contains(term))) ||
                Db.CrmSalespeople.IgnoreQueryFilters().Any(s => s.TenantId == tenantId && s.Id == x.OwnerSalespersonId && (s.DisplayName.Contains(term) || s.Code.Contains(term))));
        }
        var total = await q.CountAsync(ct);
        var desc = string.Equals(sortDir, "desc", StringComparison.OrdinalIgnoreCase);
        var ordered = (sortBy ?? "updatedAtUtc").ToLowerInvariant() switch
        {
            "dealnumber" => desc ? q.OrderByDescending(x => x.DealNumber) : q.OrderBy(x => x.DealNumber),
            "expectedamount" => desc ? q.OrderByDescending(x => x.ExpectedAmount) : q.OrderBy(x => x.ExpectedAmount),
            "stage" => desc ? q.OrderByDescending(x => x.Stage) : q.OrderBy(x => x.Stage),
            "createdatutc" => desc ? q.OrderByDescending(x => x.CreatedAtUtc) : q.OrderBy(x => x.CreatedAtUtc),
            "wonatutc" => desc ? q.OrderByDescending(x => x.WonAtUtc) : q.OrderBy(x => x.WonAtUtc),
            "customer" or "customername" => desc
                ? q.OrderByDescending(x => Db.CrmCustomers.IgnoreQueryFilters().Where(c => c.Id == x.CustomerId).Select(c => c.Name).FirstOrDefault())
                : q.OrderBy(x => Db.CrmCustomers.IgnoreQueryFilters().Where(c => c.Id == x.CustomerId).Select(c => c.Name).FirstOrDefault()),
            _ => desc ? q.OrderByDescending(x => x.UpdatedAtUtc) : q.OrderBy(x => x.UpdatedAtUtc)
        };
        var items = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        var totalPages = pageSize <= 0 ? 0 : (int)Math.Ceiling(total / (double)pageSize);
        if (totalPages > 0 && page > totalPages) page = totalPages;
        return new PagedResult<CrmDeal>(items, page, pageSize, total);
    }
    public async Task<IReadOnlyList<CrmDeal>> ListByStageAsync(Guid tenantId, string stage, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().Where(x => x.TenantId == tenantId && x.Stage == stage).ToListAsync(ct);
    public async Task<IReadOnlyList<CrmDeal>> ListAllAsync(Guid tenantId, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().Where(x => x.TenantId == tenantId).ToListAsync(ct);
    public async Task<int> CountAsync(Guid tenantId, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().CountAsync(x => x.TenantId == tenantId, ct);
}

public sealed class CrmQuotationRepository : RepositoryBase<CrmQuotation>, ICrmQuotationRepository
{
    public CrmQuotationRepository(ErpDbContext db) : base(db) { }
    public async Task<CrmQuotation?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == id, ct);
    public async Task<Guid?> GetDealIdAsync(Guid tenantId, Guid id, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().Where(x => x.TenantId == tenantId && x.Id == id).Select(x => (Guid?)x.DealId).FirstOrDefaultAsync(ct);
    public async Task<CrmQuotation?> GetByIdForUpdateAsync(Guid tenantId, Guid id, CancellationToken ct = default)
        => await Set.FromSqlInterpolated($"SELECT * FROM dbo.CrmQuotations WITH (UPDLOCK, ROWLOCK) WHERE Id = {id} AND TenantId = {tenantId}").IgnoreQueryFilters().FirstOrDefaultAsync(ct);
    public async Task<IReadOnlyList<CrmQuotation>> ListByDealAsync(Guid tenantId, Guid dealId, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().Where(x => x.TenantId == tenantId && x.DealId == dealId).OrderBy(x => x.VersionNumber).ToListAsync(ct);
    public async Task<IReadOnlyList<CrmQuotation>> ListAllAsync(Guid tenantId, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().Where(x => x.TenantId == tenantId).OrderByDescending(x => x.CreatedAtUtc).ToListAsync(ct);
    public async Task<IReadOnlyList<CrmQuotation>> ListByStatusAsync(Guid tenantId, string status, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().Where(x => x.TenantId == tenantId && x.Status == status).ToListAsync(ct);
    public async Task<IReadOnlyList<CrmQuotation>> ListDueForExpiryAsync(Guid tenantId, DateTime nowUtc, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().Where(x => x.TenantId == tenantId && x.Status == CrmConstants.QuotationStatuses.Sent && x.ValidUntilUtc != null && x.ValidUntilUtc <= nowUtc).OrderBy(x => x.ValidUntilUtc).ToListAsync(ct);
    public async Task<IReadOnlyList<CrmQuotation>> ListExpiringAsync(Guid tenantId, DateTime nowUtc, DateTime untilUtc, Guid? ownerSalespersonId, CancellationToken ct = default)
    {
        var q = Set.IgnoreQueryFilters().Where(x => x.TenantId == tenantId && x.Status == CrmConstants.QuotationStatuses.Sent && x.ValidUntilUtc != null && x.ValidUntilUtc > nowUtc && x.ValidUntilUtc <= untilUtc);
        if (ownerSalespersonId.HasValue)
        {
            var owner = ownerSalespersonId.Value;
            q = q.Where(x => Db.CrmDeals.IgnoreQueryFilters().Any(d => d.TenantId == tenantId && d.Id == x.DealId && d.OwnerSalespersonId == owner));
        }
        return await q.OrderBy(x => x.ValidUntilUtc).ToListAsync(ct);
    }
    public async Task<IReadOnlyList<CrmQuotation>> ListPendingApprovalsAsync(Guid tenantId, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().Where(x => x.TenantId == tenantId && x.Status == CrmConstants.QuotationStatuses.Draft && x.ApprovalStatus == CrmConstants.ApprovalStatuses.Pending).OrderBy(x => x.UpdatedAtUtc).ToListAsync(ct);
    public async Task<PagedResult<CrmQuotation>> ListPagedAsync(Guid tenantId, int page, int pageSize, string? status, Guid? dealId, string? search, string? sortBy, string? sortDir, Guid? ownerSalespersonId, CancellationToken ct = default)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 200);
        var q = Set.IgnoreQueryFilters().Where(x => x.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(x => x.Status == status);
        if (dealId.HasValue) q = q.Where(x => x.DealId == dealId.Value);
        if (ownerSalespersonId.HasValue)
        {
            var owner = ownerSalespersonId.Value;
            q = q.Where(x => Db.CrmDeals.IgnoreQueryFilters().Any(d => d.TenantId == tenantId && d.Id == x.DealId && d.OwnerSalespersonId == owner));
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            q = q.Where(x => Db.CrmDeals.IgnoreQueryFilters().Any(d => d.TenantId == tenantId && d.Id == x.DealId && (d.DealNumber.Contains(term) || (d.Title != null && d.Title.Contains(term)))) ||
                Db.CrmDeals.IgnoreQueryFilters().Any(d => d.TenantId == tenantId && d.Id == x.DealId && Db.CrmCustomers.IgnoreQueryFilters().Any(c => c.TenantId == tenantId && c.Id == d.CustomerId && c.Name.Contains(term))));
        }
        var total = await q.CountAsync(ct);
        var desc = string.Equals(sortDir, "desc", StringComparison.OrdinalIgnoreCase);
        var ordered = (sortBy ?? "updatedAtUtc").ToLowerInvariant() switch
        {
            "versionnumber" => desc ? q.OrderByDescending(x => x.VersionNumber) : q.OrderBy(x => x.VersionNumber),
            "totalamount" => desc ? q.OrderByDescending(x => x.TotalAmount) : q.OrderBy(x => x.TotalAmount),
            "status" => desc ? q.OrderByDescending(x => x.Status) : q.OrderBy(x => x.Status),
            "sentatutc" => desc ? q.OrderByDescending(x => x.SentAtUtc) : q.OrderBy(x => x.SentAtUtc),
            "createdatutc" => desc ? q.OrderByDescending(x => x.CreatedAtUtc) : q.OrderBy(x => x.CreatedAtUtc),
            _ => desc ? q.OrderByDescending(x => x.UpdatedAtUtc) : q.OrderBy(x => x.UpdatedAtUtc)
        };
        var items = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<CrmQuotation>(items, page, pageSize, total);
    }
    public async Task<int> MaxVersionAsync(Guid tenantId, Guid dealId, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().Where(x => x.TenantId == tenantId && x.DealId == dealId).Select(x => (int?)x.VersionNumber).MaxAsync(ct) ?? 0;
    public async Task<bool> AnyAcceptedAsync(Guid tenantId, Guid dealId, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().AnyAsync(x => x.TenantId == tenantId && x.DealId == dealId && x.Status == CrmConstants.QuotationStatuses.Accepted, ct);
    public async Task<IReadOnlyList<CrmQuotationLine>> ListLinesAsync(Guid tenantId, Guid quotationId, CancellationToken ct = default)
        => await Db.CrmQuotationLines.IgnoreQueryFilters().Where(x => x.TenantId == tenantId && x.QuotationId == quotationId).OrderBy(x => x.CreatedAtUtc).ThenBy(x => x.Id).ToListAsync(ct);
    public async Task<CrmQuotationLine?> GetLineAsync(Guid tenantId, Guid quotationId, Guid lineId, CancellationToken ct = default)
        => await Db.CrmQuotationLines.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.QuotationId == quotationId && x.Id == lineId, ct);
    public async Task AddLineAsync(CrmQuotationLine line, CancellationToken ct = default) => await Db.CrmQuotationLines.AddAsync(line, ct);
    public Task UpdateLineAsync(CrmQuotationLine line, CancellationToken ct = default) { Db.CrmQuotationLines.Update(line); return Task.CompletedTask; }
    public Task DeleteLineAsync(CrmQuotationLine line, CancellationToken ct = default) { Db.CrmQuotationLines.Remove(line); return Task.CompletedTask; }
    public async Task<IReadOnlyList<CrmQuotationApproval>> ListApprovalsAsync(Guid tenantId, Guid quotationId, CancellationToken ct = default)
        => await Db.CrmQuotationApprovals.IgnoreQueryFilters().Where(x => x.TenantId == tenantId && x.QuotationId == quotationId).OrderBy(x => x.RequestedAtUtc).ThenBy(x => x.Id).ToListAsync(ct);
    public async Task<CrmQuotationApproval?> GetLatestPendingApprovalAsync(Guid tenantId, Guid quotationId, CancellationToken ct = default)
        => await Db.CrmQuotationApprovals.IgnoreQueryFilters().Where(x => x.TenantId == tenantId && x.QuotationId == quotationId && x.Decision == "Pending").OrderByDescending(x => x.RequestedAtUtc).ThenByDescending(x => x.Id).FirstOrDefaultAsync(ct);
    public async Task<CrmQuotationApproval?> GetLatestApprovalAsync(Guid tenantId, Guid quotationId, CancellationToken ct = default)
        => await Db.CrmQuotationApprovals.IgnoreQueryFilters().Where(x => x.TenantId == tenantId && x.QuotationId == quotationId).OrderByDescending(x => x.RequestedAtUtc).ThenByDescending(x => x.Id).FirstOrDefaultAsync(ct);
    public async Task AddApprovalAsync(CrmQuotationApproval approval, CancellationToken ct = default) => await Db.CrmQuotationApprovals.AddAsync(approval, ct);
    public Task UpdateApprovalAsync(CrmQuotationApproval approval, CancellationToken ct = default) { Db.CrmQuotationApprovals.Update(approval); return Task.CompletedTask; }
    public async Task<IReadOnlyList<CrmQuotationEvidence>> ListEvidenceAsync(Guid tenantId, Guid quotationId, CancellationToken ct = default)
        => await Db.CrmQuotationEvidence.IgnoreQueryFilters().Where(x => x.TenantId == tenantId && x.QuotationId == quotationId).OrderBy(x => x.RecordedAtUtc).ToListAsync(ct);
    public async Task AddEvidenceAsync(CrmQuotationEvidence evidence, CancellationToken ct = default) => await Db.CrmQuotationEvidence.AddAsync(evidence, ct);
    public async Task<CrmQuotationPdf?> GetPdfRecordAsync(Guid tenantId, Guid quotationId, CancellationToken ct = default)
        => await Db.CrmQuotationPdfs.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.QuotationId == quotationId, ct);
    public async Task AddPdfRecordAsync(CrmQuotationPdf pdf, CancellationToken ct = default) => await Db.CrmQuotationPdfs.AddAsync(pdf, ct);
    public Task UpdatePdfRecordAsync(CrmQuotationPdf pdf, CancellationToken ct = default) { Db.CrmQuotationPdfs.Update(pdf); return Task.CompletedTask; }
    public async Task<int> CountAsync(Guid tenantId, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().CountAsync(x => x.TenantId == tenantId, ct);
}

public sealed class CrmIdempotencyRepository : RepositoryBase<CrmIdempotencyKey>, ICrmIdempotencyRepository
{
    public CrmIdempotencyRepository(ErpDbContext db) : base(db) { }
    public async Task<CrmIdempotencyKey?> GetAsync(Guid tenantId, string key, string operationScope, Guid actorUserId, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Key == key && x.OperationScope == operationScope && x.ActorUserId == actorUserId, ct);
}

public sealed class CrmNoticeLogRepository : RepositoryBase<CrmNoticeLog>, ICrmNoticeLogRepository
{
    public CrmNoticeLogRepository(ErpDbContext db) : base(db) { }
    public async Task<bool> ExistsAsync(Guid tenantId, string dedupeKey, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().AnyAsync(x => x.TenantId == tenantId && x.DedupeKey == dedupeKey, ct);
    public async Task<IReadOnlyList<CrmNoticeLog>> ListByQuotationAsync(Guid tenantId, Guid quotationId, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().Where(x => x.TenantId == tenantId && x.QuotationId == quotationId).OrderBy(x => x.CreatedAtUtc).ToListAsync(ct);
}

public sealed class CrmSettingsRepository : RepositoryBase<CrmSetting>, ICrmSettingsRepository
{
    public CrmSettingsRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<CrmSetting>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().Where(x => x.TenantId == tenantId).OrderBy(x => x.Key).ToListAsync(ct);
    public async Task<CrmSetting?> GetAsync(Guid tenantId, string key, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Key == key, ct);
}
