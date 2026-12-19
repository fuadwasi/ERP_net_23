using Erp.Application;
using Erp.Domain.Entities;

namespace Erp.Modules.Crm.Application;

public interface ICrmCustomerRepository
{
    Task<CrmCustomer?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct = default);
    Task<CrmCustomer?> GetByCodeAsync(Guid tenantId, string code, CancellationToken ct = default);
    Task<IReadOnlyList<CrmCustomer>> ListAsync(Guid tenantId, string? search = null, bool includeInactive = true, CancellationToken ct = default);
    Task<bool> IsReferencedByDealAsync(Guid tenantId, Guid customerId, CancellationToken ct = default);
    Task AddAsync(CrmCustomer entity, CancellationToken ct = default);
    Task UpdateAsync(CrmCustomer entity, CancellationToken ct = default);
    Task DeleteAsync(CrmCustomer entity, CancellationToken ct = default);
}

public interface ICrmProductRepository
{
    Task<CrmProduct?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct = default);
    Task<CrmProduct?> GetByCodeAsync(Guid tenantId, string code, CancellationToken ct = default);
    Task<IReadOnlyList<CrmProduct>> ListAsync(Guid tenantId, string? search = null, Guid? priceListId = null, bool includeInactive = true, CancellationToken ct = default);
    Task<bool> IsReferencedByQuotationAsync(Guid tenantId, Guid productId, CancellationToken ct = default);
    Task AddAsync(CrmProduct entity, CancellationToken ct = default);
    Task UpdateAsync(CrmProduct entity, CancellationToken ct = default);
    Task DeleteAsync(CrmProduct entity, CancellationToken ct = default);
}

public interface ICrmPriceListRepository
{
    Task<CrmPriceList?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct = default);
    Task<CrmPriceList?> GetByCodeAsync(Guid tenantId, string code, CancellationToken ct = default);
    Task<IReadOnlyList<CrmPriceList>> ListAsync(Guid tenantId, string? search = null, bool includeInactive = true, CancellationToken ct = default);
    Task<IReadOnlyList<CrmPriceListItem>> ListItemsAsync(Guid tenantId, Guid? priceListId = null, Guid? productId = null, bool includeInactive = true, CancellationToken ct = default);
    Task<CrmPriceListItem?> GetItemAsync(Guid tenantId, Guid id, CancellationToken ct = default);
    Task<CrmPriceListItem?> FindCurrentItemAsync(Guid tenantId, Guid productId, Guid? priceListId = null, int? version = null, CancellationToken ct = default);
    Task<CrmPriceListItem?> GetItemByVersionAsync(Guid tenantId, Guid priceListId, int version, Guid productId, CancellationToken ct = default);
    Task AddAsync(CrmPriceList entity, CancellationToken ct = default);
    Task UpdateAsync(CrmPriceList entity, CancellationToken ct = default);
    Task DeleteAsync(CrmPriceList entity, CancellationToken ct = default);
    Task AddItemAsync(CrmPriceListItem entity, CancellationToken ct = default);
    Task UpdateItemAsync(CrmPriceListItem entity, CancellationToken ct = default);
    Task DeleteItemAsync(CrmPriceListItem entity, CancellationToken ct = default);
}

public interface ICrmSalespersonRepository
{
    Task<CrmSalesperson?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct = default);
    Task<CrmSalesperson?> GetByCodeAsync(Guid tenantId, string code, CancellationToken ct = default);
    Task<CrmSalesperson?> GetByUserIdAsync(Guid tenantId, Guid userId, CancellationToken ct = default);
    Task<CrmSalesperson?> GetByMembershipIdAsync(Guid tenantId, Guid membershipId, CancellationToken ct = default);
    Task<IReadOnlyList<CrmSalesperson>> ListAsync(Guid tenantId, string? search = null, bool includeInactive = true, CancellationToken ct = default);
    Task<bool> IsReferencedByDealAsync(Guid tenantId, Guid salespersonId, CancellationToken ct = default);
    Task AddAsync(CrmSalesperson entity, CancellationToken ct = default);
    Task UpdateAsync(CrmSalesperson entity, CancellationToken ct = default);
    Task DeleteAsync(CrmSalesperson entity, CancellationToken ct = default);
}

public interface ICrmDealRepository
{
    Task<CrmDeal?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct = default);
    Task<CrmDeal?> GetByIdForUpdateAsync(Guid tenantId, Guid id, CancellationToken ct = default);
    Task<CrmDeal?> GetByNumberAsync(Guid tenantId, string dealNumber, CancellationToken ct = default);
    Task<PagedResult<CrmDeal>> ListPagedAsync(Guid tenantId, int page, int pageSize, string? stage, Guid? customerId, string? search, string? sortBy, string? sortDir, Guid? ownerSalespersonId, CancellationToken ct = default);
    Task<IReadOnlyList<CrmDeal>> ListByStageAsync(Guid tenantId, string stage, CancellationToken ct = default);
    Task<IReadOnlyList<CrmDeal>> ListAllAsync(Guid tenantId, CancellationToken ct = default);
    Task<int> CountAsync(Guid tenantId, CancellationToken ct = default);
    Task AddAsync(CrmDeal entity, CancellationToken ct = default);
    Task UpdateAsync(CrmDeal entity, CancellationToken ct = default);
}

public interface ICrmQuotationRepository
{
    Task<CrmQuotation?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct = default);
    Task<Guid?> GetDealIdAsync(Guid tenantId, Guid id, CancellationToken ct = default);
    Task<CrmQuotation?> GetByIdForUpdateAsync(Guid tenantId, Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<CrmQuotation>> ListByDealAsync(Guid tenantId, Guid dealId, CancellationToken ct = default);
    Task<IReadOnlyList<CrmQuotation>> ListAllAsync(Guid tenantId, CancellationToken ct = default);
    Task<IReadOnlyList<CrmQuotation>> ListByStatusAsync(Guid tenantId, string status, CancellationToken ct = default);
    Task<IReadOnlyList<CrmQuotation>> ListDueForExpiryAsync(Guid tenantId, DateTime nowUtc, CancellationToken ct = default);
    Task<IReadOnlyList<CrmQuotation>> ListExpiringAsync(Guid tenantId, DateTime nowUtc, DateTime untilUtc, Guid? ownerSalespersonId, CancellationToken ct = default);
    Task<IReadOnlyList<CrmQuotation>> ListPendingApprovalsAsync(Guid tenantId, CancellationToken ct = default);
    Task<PagedResult<CrmQuotation>> ListPagedAsync(Guid tenantId, int page, int pageSize, string? status, Guid? dealId, string? search, string? sortBy, string? sortDir, Guid? ownerSalespersonId, CancellationToken ct = default);
    Task<int> MaxVersionAsync(Guid tenantId, Guid dealId, CancellationToken ct = default);
    Task<bool> AnyAcceptedAsync(Guid tenantId, Guid dealId, CancellationToken ct = default);
    Task<IReadOnlyList<CrmQuotationLine>> ListLinesAsync(Guid tenantId, Guid quotationId, CancellationToken ct = default);
    Task<CrmQuotationLine?> GetLineAsync(Guid tenantId, Guid quotationId, Guid lineId, CancellationToken ct = default);
    Task AddLineAsync(CrmQuotationLine line, CancellationToken ct = default);
    Task UpdateLineAsync(CrmQuotationLine line, CancellationToken ct = default);
    Task DeleteLineAsync(CrmQuotationLine line, CancellationToken ct = default);
    Task<IReadOnlyList<CrmQuotationApproval>> ListApprovalsAsync(Guid tenantId, Guid quotationId, CancellationToken ct = default);
    Task<CrmQuotationApproval?> GetLatestPendingApprovalAsync(Guid tenantId, Guid quotationId, CancellationToken ct = default);
    Task<CrmQuotationApproval?> GetLatestApprovalAsync(Guid tenantId, Guid quotationId, CancellationToken ct = default);
    Task AddApprovalAsync(CrmQuotationApproval approval, CancellationToken ct = default);
    Task UpdateApprovalAsync(CrmQuotationApproval approval, CancellationToken ct = default);
    Task<IReadOnlyList<CrmQuotationEvidence>> ListEvidenceAsync(Guid tenantId, Guid quotationId, CancellationToken ct = default);
    Task AddEvidenceAsync(CrmQuotationEvidence evidence, CancellationToken ct = default);
    Task<CrmQuotationPdf?> GetPdfRecordAsync(Guid tenantId, Guid quotationId, CancellationToken ct = default);
    Task AddPdfRecordAsync(CrmQuotationPdf pdf, CancellationToken ct = default);
    Task UpdatePdfRecordAsync(CrmQuotationPdf pdf, CancellationToken ct = default);
    Task AddAsync(CrmQuotation entity, CancellationToken ct = default);
    Task UpdateAsync(CrmQuotation entity, CancellationToken ct = default);
    Task<int> CountAsync(Guid tenantId, CancellationToken ct = default);
}

public interface ICrmIdempotencyRepository
{
    Task<CrmIdempotencyKey?> GetAsync(Guid tenantId, string key, string operationScope, Guid actorUserId, CancellationToken ct = default);
    Task AddAsync(CrmIdempotencyKey entity, CancellationToken ct = default);
    Task UpdateAsync(CrmIdempotencyKey entity, CancellationToken ct = default);
}

public interface ICrmNoticeLogRepository
{
    Task<bool> ExistsAsync(Guid tenantId, string dedupeKey, CancellationToken ct = default);
    Task AddAsync(CrmNoticeLog entity, CancellationToken ct = default);
    Task<IReadOnlyList<CrmNoticeLog>> ListByQuotationAsync(Guid tenantId, Guid quotationId, CancellationToken ct = default);
}

public interface ICrmSettingsRepository
{
    Task<IReadOnlyList<CrmSetting>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default);
    Task<CrmSetting?> GetAsync(Guid tenantId, string key, CancellationToken ct = default);
    Task AddAsync(CrmSetting entity, CancellationToken ct = default);
    Task UpdateAsync(CrmSetting entity, CancellationToken ct = default);
}

public sealed record CrmPdfLine(string ProductCode, string ProductName, int Quantity, decimal UnitPrice, decimal LineTotal);

public sealed record CrmPdfModel(string CompanyName, string DealNumber, int VersionNumber, string Status, string CustomerName, string? CustomerContact, string? CustomerEmail, string Currency, string IssuedDateDisplay, string ValidUntilDisplay, IReadOnlyList<CrmPdfLine> Lines, decimal TotalAmount, string TermsText, string ContentHash, bool IsDraft, string Locale, string OwnerName);

public interface ICrmPdfRenderer
{
    byte[] RenderQuotationPdf(CrmPdfModel model);
}
