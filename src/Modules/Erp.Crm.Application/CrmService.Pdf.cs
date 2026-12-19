using System.Security.Cryptography;
using Erp.Application;
using Erp.Domain.Entities;

namespace Erp.Modules.Crm.Application;

public sealed partial class CrmService
{
    private static string Sha256Bytes(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    public async Task<CrmPdfResult> GetQuotationPdfAsync(Guid tenantId, Guid quotationId, string? locale = null, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.QuotationsPdf, resourceType: "CrmQuotation", resourceId: quotationId.ToString(), ct: ct);
        var (_, userId) = ActorIds();
        var quotation = await GetAccessibleQuotationAsync(tenantId, userId, _context.MembershipId, quotationId, ct);
        var deal = await _deals.GetByIdAsync(tenantId, quotation.DealId, ct) ?? throw NotFound();
        var tenant = await _tenants.GetByIdAsync(tenantId, ct);
        var resolvedLocale = _formatter.ResolveLocale(locale, null, tenant?.DefaultLanguage);
        var terms = await GetSettingStringAsync(tenantId, "Crm:Quotation:PdfTermsText", string.Empty, ct);
        var customer = await _customers.GetByIdAsync(tenantId, deal.CustomerId, ct);
        var owner = await _salespeople.GetByIdAsync(tenantId, deal.OwnerSalespersonId, ct);
        var companyName = tenant?.LegalName ?? tenant?.Name ?? "ERP_net_23";
        var partySnapshot = Sha256($"{companyName}|{customer?.Name}|{customer?.ContactName}|{customer?.Email}|{owner?.DisplayName}")[..16];
        // Include status, locale, terms and party display names so Draft watermarks never leak onto Sent/final
        // copies and localized/term/name changes regenerate instead of returning a stale stored artifact.
        var sourceKey = $"{quotation.ContentHash}|{quotation.Status}|{resolvedLocale}|{Sha256(terms)[..16]}|{partySnapshot}";
        var existing = await _quotations.GetPdfRecordAsync(tenantId, quotation.Id, ct);
        if (existing is not null && !string.IsNullOrWhiteSpace(existing.DocumentStorageKey) &&
            string.Equals(existing.SourceContentHash, sourceKey, StringComparison.Ordinal))
        {
            try
            {
                var stored = await _storage.ReadAsync(existing.DocumentStorageKey!, ct);
                if (stored.Length > 0 && string.Equals(Sha256Bytes(stored), existing.ContentHash, StringComparison.Ordinal))
                    return new CrmPdfResult(stored, existing.FileName, existing.ContentHash);
            }
            catch (ErpException) { /* regenerate below */ }
        }

        var lines = await _quotations.ListLinesAsync(tenantId, quotation.Id, ct);
        var issuedUtc = quotation.SentAtUtc ?? quotation.CreatedAtUtc;
        var model = new CrmPdfModel(
            companyName,
            deal.DealNumber,
            quotation.VersionNumber,
            quotation.Status,
            customer?.Name ?? string.Empty,
            customer?.ContactName,
            customer?.Email,
            quotation.Currency,
            _formatter.FormatDate(issuedUtc, resolvedLocale),
            quotation.ValidUntilUtc.HasValue ? _formatter.FormatDate(quotation.ValidUntilUtc.Value, resolvedLocale) : string.Empty,
            lines.Select(l => new CrmPdfLine(l.ProductCodeSnapshot, l.ProductNameSnapshot, l.Quantity, l.UnitPriceSnapshot, l.LineTotal)).ToList(),
            quotation.TotalAmount,
            terms,
            quotation.ContentHash ?? string.Empty,
            quotation.Status == CrmConstants.QuotationStatuses.Draft,
            resolvedLocale,
            owner?.DisplayName ?? string.Empty);
        var bytes = _pdfRenderer.RenderQuotationPdf(model);
        var hash = Sha256Bytes(bytes);
        var fileName = $"quotation-{deal.DealNumber}-v{quotation.VersionNumber}.pdf";
        var storageKey = await _storage.SaveAsync(tenantId, "CRM", fileName, bytes, ct);
        var now = _clock.UtcNow;
        if (existing is null)
        {
            existing = new CrmQuotationPdf
            {
                TenantId = tenantId,
                QuotationId = quotation.Id,
                ContentHash = hash,
                SourceContentHash = sourceKey,
                DocumentStorageKey = storageKey,
                FileName = fileName,
                GeneratedAtUtc = now,
                GeneratedByUserId = userId
            };
            await _quotations.AddPdfRecordAsync(existing, ct);
        }
        else
        {
            existing.ContentHash = hash; existing.SourceContentHash = sourceKey; existing.DocumentStorageKey = storageKey;
            existing.FileName = fileName; existing.GeneratedAtUtc = now; existing.GeneratedByUserId = userId;
            await _quotations.UpdatePdfRecordAsync(existing, ct);
        }
        await AppendAuditAsync(tenantId, "crm.quotation.pdf.generate", "CrmQuotation", quotation.Id, new { pdfHash = hash, sourceContentHash = quotation.ContentHash, fileName, draft = quotation.Status == CrmConstants.QuotationStatuses.Draft, version = quotation.VersionNumber, locale = resolvedLocale }, userId, ct);
        return new CrmPdfResult(bytes, fileName, hash);
    }
}
