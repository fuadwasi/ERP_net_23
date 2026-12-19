using Erp.Application;
using Erp.Domain.Entities;

namespace Erp.Modules.Crm.Application;

public sealed partial class CrmService
{
    private async Task<DashboardSnapshot> BuildDashboardSnapshotAsync(Guid tenantId, int year, int month, CancellationToken ct)
    {
        var (startUtc, endUtc) = CrmDashboardPolicy.MonthBoundsUtc(year, month);
        var now = _clock.UtcNow;
        var deals = await _deals.ListAllAsync(tenantId, ct);
        var quotes = await _quotations.ListAllAsync(tenantId, ct);
        var quoteMap = quotes.ToDictionary(q => q.Id);
        var customers = (await _customers.ListAsync(tenantId, null, true, ct)).ToDictionary(c => c.Id);
        var salespeople = (await _salespeople.ListAsync(tenantId, null, true, ct)).ToDictionary(s => s.Id);

        var wonDeals = deals.Where(d => d.Stage == CrmConstants.DealStages.Won && CrmDashboardPolicy.IsInMonth(d.WonAtUtc, startUtc, endUtc)).ToList();
        decimal totalWonValue = 0m;
        foreach (var d in wonDeals)
        {
            if (d.WonQuotationId.HasValue && quoteMap.TryGetValue(d.WonQuotationId.Value, out var wq)) totalWonValue += wq.TotalAmount;
        }
        var acceptedQuotes = quotes.Where(q => q.Status == CrmConstants.QuotationStatuses.Accepted && CrmDashboardPolicy.IsInMonth(q.AcceptedAtUtc, startUtc, endUtc)).ToList();
        var sentQuotes = quotes.Where(q => CrmDashboardPolicy.IsInMonth(q.SentAtUtc, startUtc, endUtc)).ToList();
        var pipelineQuotes = quotes.Where(q => q.Status == CrmConstants.QuotationStatuses.Sent && q.ValidUntilUtc.HasValue && q.ValidUntilUtc.Value > now).ToList();
        var lostDeals = deals.Where(d => d.Stage == CrmConstants.DealStages.Lost && CrmDashboardPolicy.IsInMonth(d.LostAtUtc, startUtc, endUtc)).ToList();
        var lostByReason = lostDeals.GroupBy(d => d.LostReasonCode ?? "Unknown").ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);
        var needReassign = deals.Where(d => d.Stage == CrmConstants.DealStages.Open && salespeople.TryGetValue(d.OwnerSalespersonId, out var owner) && !owner.IsActive).ToList();
        return new DashboardSnapshot(year, month, startUtc, endUtc, now, deals, quotes, quoteMap, customers, salespeople, wonDeals, totalWonValue, acceptedQuotes, sentQuotes, pipelineQuotes, lostDeals, lostByReason, needReassign);
    }

    private sealed record DashboardSnapshot(
        int Year, int Month, DateTime StartUtc, DateTime EndUtc, DateTime Now,
        IReadOnlyList<CrmDeal> Deals, IReadOnlyList<CrmQuotation> Quotes, Dictionary<Guid, CrmQuotation> QuoteMap,
        Dictionary<Guid, CrmCustomer> Customers, Dictionary<Guid, CrmSalesperson> Salespeople,
        IReadOnlyList<CrmDeal> WonDeals, decimal TotalWonValue, IReadOnlyList<CrmQuotation> AcceptedQuotes,
        IReadOnlyList<CrmQuotation> SentQuotes, IReadOnlyList<CrmQuotation> PipelineQuotes, IReadOnlyList<CrmDeal> LostDeals,
        Dictionary<string, int> LostByReason, IReadOnlyList<CrmDeal> NeedReassignment);

    public async Task<CrmDashboardDto> GetDirectorDashboardAsync(Guid tenantId, string? month, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.DashboardDirector, ct: ct);
        var (year, monthNumber) = CrmDashboardPolicy.ParseMonth(month, _clock.UtcNow);
        var s = await BuildDashboardSnapshotAsync(tenantId, year, monthNumber, ct);
        var monthLabel = $"{year:D4}-{monthNumber:D2}";
        var acceptedCount = s.AcceptedQuotes.Count;
        var sentCount = s.SentQuotes.Count;
        decimal? ratio = sentCount == 0 ? null : decimal.Round(acceptedCount * 100m / sentCount, 2, MidpointRounding.AwayFromZero);
        return new CrmDashboardDto(
            monthLabel, s.WonDeals.Count, decimal.Round(s.TotalWonValue, 2, MidpointRounding.AwayFromZero),
            acceptedCount, sentCount, $"{acceptedCount} of {sentCount}", ratio,
            decimal.Round(s.PipelineQuotes.Sum(q => q.TotalAmount), 2, MidpointRounding.AwayFromZero),
            s.LostByReason, s.NeedReassignment.Count, s.LostDeals.Count);
    }

    public async Task<CrmDashboardDrillDto> GetDirectorDrillAsync(Guid tenantId, string? metric, string? month, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.DashboardDirector, ct: ct);
        if (string.IsNullOrWhiteSpace(metric)) throw new ErpException(422, ErrorCodes.ValidationFailed, "metric is required.", new { field = "metric" });
        var (year, monthNumber) = CrmDashboardPolicy.ParseMonth(month, _clock.UtcNow);
        var s = await BuildDashboardSnapshotAsync(tenantId, year, monthNumber, ct);
        var monthLabel = $"{year:D4}-{monthNumber:D2}";
        var normalized = metric.Trim().ToLowerInvariant();
        List<object> items;
        switch (normalized)
        {
            case "deals-won":
                items = s.WonDeals.Select(d => (object)new
                {
                    dealId = d.Id,
                    d.DealNumber,
                    customerName = s.Customers.GetValueOrDefault(d.CustomerId)?.Name,
                    ownerName = s.Salespeople.GetValueOrDefault(d.OwnerSalespersonId)?.DisplayName,
                    d.WonAtUtc,
                    wonQuotationId = d.WonQuotationId,
                    totalAmount = d.WonQuotationId.HasValue && s.QuoteMap.TryGetValue(d.WonQuotationId.Value, out var q) ? q.TotalAmount : 0m,
                    expectedAmount = d.ExpectedAmount
                }).ToList();
                break;
            case "accepted":
                items = s.AcceptedQuotes.Select(q => (object)QuotationDrill(q, s)).ToList();
                break;
            case "sent":
                items = s.SentQuotes.Select(q => (object)QuotationDrill(q, s)).ToList();
                break;
            case "pipeline":
                items = s.PipelineQuotes.Select(q => (object)QuotationDrill(q, s)).ToList();
                break;
            case "lost":
                items = s.LostDeals.Select(d => (object)new
                {
                    dealId = d.Id,
                    d.DealNumber,
                    customerName = s.Customers.GetValueOrDefault(d.CustomerId)?.Name,
                    d.LostAtUtc,
                    d.LostReasonCode,
                    d.LostReasonText,
                    d.ExpectedAmount
                }).ToList();
                break;
            case "needs-reassignment":
                items = s.NeedReassignment.Select(d => (object)new
                {
                    dealId = d.Id,
                    d.DealNumber,
                    customerName = s.Customers.GetValueOrDefault(d.CustomerId)?.Name,
                    ownerSalespersonId = d.OwnerSalespersonId,
                    ownerName = s.Salespeople.GetValueOrDefault(d.OwnerSalespersonId)?.DisplayName,
                    ownerIsActive = s.Salespeople.GetValueOrDefault(d.OwnerSalespersonId)?.IsActive,
                    d.Stage,
                    d.ExpectedAmount,
                    d.UpdatedAtUtc
                }).ToList();
                break;
            default:
                throw new ErpException(422, ErrorCodes.ValidationFailed, "Unsupported drill metric.", new { field = "metric" });
        }
        return new CrmDashboardDrillDto(normalized, monthLabel, items, items.Count);
    }

    private static object QuotationDrill(CrmQuotation q, DashboardSnapshot s)
    {
        var deal = s.Deals.FirstOrDefault(d => d.Id == q.DealId);
        return new
        {
            quotationId = q.Id,
            q.DealId,
            dealNumber = deal?.DealNumber,
            customerName = deal is not null ? s.Customers.GetValueOrDefault(deal.CustomerId)?.Name : null,
            q.VersionNumber,
            q.Status,
            q.TotalAmount,
            q.SentAtUtc,
            q.ValidUntilUtc,
            q.AcceptedAtUtc,
            q.RejectedAtUtc,
            q.ExpiredAtUtc
        };
    }
}
