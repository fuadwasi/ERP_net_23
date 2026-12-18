using Erp.Application;

namespace Erp.Modules.Crm.Application;

public sealed partial class CrmService
{
    private static CrmAuditDto ToDto(Erp.Domain.Entities.AuditEvent a) =>
        new(a.Id, a.SequenceNumber, a.Action, a.ResourceType, a.ResourceId, a.Outcome, a.ActorUserId, a.OccurredAtUtc, a.CorrelationId, a.DetailsJson);

    private async Task<List<Erp.Domain.Entities.AuditEvent>> LoadDealAuditEventsAsync(Guid tenantId, Guid dealId, CancellationToken ct)
    {
        var events = new List<Erp.Domain.Entities.AuditEvent>();
        events.AddRange(await _audit.ListByResourceAsync(tenantId, "CrmDeal", dealId.ToString(), 200, ct));
        var quotes = await _quotations.ListByDealAsync(tenantId, dealId, ct);
        foreach (var quote in quotes)
            events.AddRange(await _audit.ListByResourceAsync(tenantId, "CrmQuotation", quote.Id.ToString(), 200, ct));
        return events.OrderByDescending(e => e.OccurredAtUtc).ThenByDescending(e => e.SequenceNumber).ToList();
    }

    public async Task<IReadOnlyList<CrmAuditDto>> GetDealAuditAsync(Guid tenantId, Guid dealId, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.AuditRead, resourceType: "CrmDeal", resourceId: dealId.ToString(), ct: ct);
        var (_, userId) = ActorIds();
        var deal = await GetAccessibleDealAsync(tenantId, userId, _context.MembershipId, dealId, ct);
        return (await LoadDealAuditEventsAsync(tenantId, deal.Id, ct)).Select(ToDto).ToList();
    }

    public async Task<IReadOnlyList<CrmAuditDto>> GetQuotationAuditAsync(Guid tenantId, Guid quotationId, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.AuditRead, resourceType: "CrmQuotation", resourceId: quotationId.ToString(), ct: ct);
        var (_, userId) = ActorIds();
        var quotation = await GetAccessibleQuotationAsync(tenantId, userId, _context.MembershipId, quotationId, ct);
        var events = new List<Erp.Domain.Entities.AuditEvent>();
        events.AddRange(await _audit.ListByResourceAsync(tenantId, "CrmQuotation", quotation.Id.ToString(), 200, ct));
        events.AddRange(await _audit.ListByResourceAsync(tenantId, "CrmDeal", quotation.DealId.ToString(), 200, ct));
        return events.OrderByDescending(e => e.OccurredAtUtc).ThenByDescending(e => e.SequenceNumber).Select(ToDto).ToList();
    }

    public async Task<IReadOnlyList<CrmAuditDto>> GetQuotationHistoryAsync(Guid tenantId, Guid quotationId, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.AuditRead, resourceType: "CrmQuotation", resourceId: quotationId.ToString(), ct: ct);
        var (_, userId) = ActorIds();
        var quotation = await GetAccessibleQuotationAsync(tenantId, userId, _context.MembershipId, quotationId, ct);
        var events = new List<Erp.Domain.Entities.AuditEvent>();
        events.AddRange(await _audit.ListByResourceAsync(tenantId, "CrmQuotation", quotation.Id.ToString(), 200, ct));
        events.AddRange(await _audit.ListByResourceAsync(tenantId, "CrmDeal", quotation.DealId.ToString(), 200, ct));
        return events.OrderBy(e => e.OccurredAtUtc).ThenBy(e => e.SequenceNumber).Select(ToDto).ToList();
    }
}
