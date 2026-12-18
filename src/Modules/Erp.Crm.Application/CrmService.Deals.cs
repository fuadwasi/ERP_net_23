using Erp.Application;
using Erp.Domain.Entities;

namespace Erp.Modules.Crm.Application;

public sealed partial class CrmService
{
    private static CrmDealDto ToDto(CrmDeal d, CrmCustomer? customer, CrmSalesperson? owner, decimal? wonTotal)
    {
        var ownerInactive = d.Stage == CrmConstants.DealStages.Open && owner is { IsActive: false };
        return new CrmDealDto(
            d.Id, d.TenantId, d.DealNumber, d.CustomerId, customer?.Name, d.OwnerSalespersonId, owner?.DisplayName,
            owner?.IsActive, d.Title, d.ExpectedAmount, d.Stage, d.WonAtUtc, d.WonQuotationId, wonTotal,
            d.Stage == CrmConstants.DealStages.Won && wonTotal.HasValue ? wonTotal.Value - d.ExpectedAmount : null,
            d.LostAtUtc, d.LostReasonCode, d.LostReasonText, d.ExpectedCloseDate, d.Notes, ownerInactive,
            d.CreatedAtUtc, d.UpdatedAtUtc);
    }

    private async Task<CrmDealDto> BuildDealDtoAsync(Guid tenantId, CrmDeal deal, CancellationToken ct)
    {
        var customer = await _customers.GetByIdAsync(tenantId, deal.CustomerId, ct);
        var owner = await _salespeople.GetByIdAsync(tenantId, deal.OwnerSalespersonId, ct);
        decimal? wonTotal = null;
        if (deal.WonQuotationId.HasValue)
        {
            var won = await _quotations.GetByIdAsync(tenantId, deal.WonQuotationId.Value, ct);
            wonTotal = won?.TotalAmount;
        }
        return ToDto(deal, customer, owner, wonTotal);
    }

    private async Task<PagedResult<CrmDealDto>> MapDealsAsync(Guid tenantId, PagedResult<CrmDeal> paged, CancellationToken ct)
    {
        var customers = (await _customers.ListAsync(tenantId, null, true, ct)).ToDictionary(x => x.Id);
        var people = (await _salespeople.ListAsync(tenantId, null, true, ct)).ToDictionary(x => x.Id);
        var quotations = (await _quotations.ListAllAsync(tenantId, ct)).ToDictionary(x => x.Id);
        var items = paged.Items.Select(d => ToDto(d, customers.GetValueOrDefault(d.CustomerId), people.GetValueOrDefault(d.OwnerSalespersonId), d.WonQuotationId.HasValue && quotations.TryGetValue(d.WonQuotationId.Value, out var q) ? q.TotalAmount : null)).ToList();
        return new PagedResult<CrmDealDto>(items, paged.Page, paged.PageSize, paged.TotalCount);
    }

    public async Task<CrmDealDto> CreateDealAsync(Guid tenantId, CrmDealCreateRequest request, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.DealsCreate, ct: ct);
        var (_, userId) = ActorIds();
        var customer = await _customers.GetByIdAsync(tenantId, request.CustomerId, ct);
        if (customer is null || !customer.IsActive)
            throw new ErpException(422, ErrorCodes.ValidationFailed, "Active customerId is required.", new { field = "customerId" });
        if (!request.ExpectedAmount.HasValue || request.ExpectedAmount.Value < 0)
            throw new ErpException(422, ErrorCodes.ValidationFailed, "expectedAmount must be a non-negative number.", new { field = "expectedAmount" });
        var director = await IsDirectorAsync(tenantId, _context.MembershipId, ct);
        CrmSalesperson? owner;
        if (request.OwnerSalespersonId.HasValue)
        {
            owner = await _salespeople.GetByIdAsync(tenantId, request.OwnerSalespersonId.Value, ct)
                ?? throw new ErpException(422, ErrorCodes.ValidationFailed, "ownerSalespersonId was not found.", new { field = "ownerSalespersonId" });
            if (!owner.IsActive) throw new ErpException(422, ErrorCodes.OwnerInactive, "OWNER_INACTIVE: selected salesperson is inactive.", new { field = "ownerSalespersonId" });
            if (!director)
            {
                var own = await CurrentSalespersonAsync(tenantId, userId, _context.MembershipId, ct);
                if (own is null || own.Id != owner.Id)
                    throw new ErpException(403, ErrorCodes.Forbidden, "Salesperson may assign only themselves as deal owner.");
            }
        }
        else
        {
            owner = await CurrentSalespersonAsync(tenantId, userId, _context.MembershipId, ct);
            if (owner is null) throw new ErpException(422, ErrorCodes.OwnerRequired, "OWNER_REQUIRED: an active salesperson profile is required to create a deal.", new { field = "ownerSalespersonId" });
            if (!owner.IsActive) throw new ErpException(422, ErrorCodes.OwnerInactive, "OWNER_INACTIVE: owner salesperson is inactive.", new { field = "ownerSalespersonId" });
        }
        return await _uow.ExecuteInTransactionAsync(async token =>
        {
            var now = _clock.UtcNow;
            var sequence = (await _deals.CountAsync(tenantId, token)) + 1;
            string dealNumber;
            // Short tenant-unique suffix avoids read-then-insert collisions when deals are created concurrently.
            do { dealNumber = $"DEAL-{now:yyyy}-{sequence:D4}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}"; sequence++; }
            while (await _deals.GetByNumberAsync(tenantId, dealNumber, token) is not null);
            var entity = new CrmDeal
            {
                TenantId = tenantId,
                DealNumber = dealNumber,
                CustomerId = customer.Id,
                OwnerSalespersonId = owner.Id,
                Title = Optional(request.Title, 256, "title"),
                ExpectedAmount = decimal.Round(request.ExpectedAmount.Value, 2, MidpointRounding.AwayFromZero),
                Stage = CrmConstants.DealStages.Open,
                ExpectedCloseDate = request.ExpectedCloseDate,
                Notes = Optional(request.Notes, 1000, "notes"),
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };
            await _deals.AddAsync(entity, token);
            await AppendAuditAsync(tenantId, "crm.deal.create", "CrmDeal", entity.Id, new
            {
                before = (object?)null,
                after = new { entity.DealNumber, entity.CustomerId, entity.OwnerSalespersonId, entity.ExpectedAmount, entity.Stage }
            }, userId, token);
            return await BuildDealDtoAsync(tenantId, entity, token);
        }, ct);
    }

    public async Task<PagedResult<CrmDealDto>> ListDealsAsync(Guid tenantId, int page, int pageSize, string? stage, Guid? customerId, string? search, string? sortBy, string? sortDir, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.DealsRead, ct: ct);
        if (!string.IsNullOrWhiteSpace(stage) && !new[] { "Open", "Won", "Lost" }.Contains(stage, StringComparer.OrdinalIgnoreCase))
            throw new ErpException(422, ErrorCodes.ValidationFailed, "Invalid stage filter.", new { field = "stage" });
        var normalizedStage = string.IsNullOrWhiteSpace(stage) ? null : new[] { "Open", "Won", "Lost" }.First(s => string.Equals(s, stage, StringComparison.OrdinalIgnoreCase));
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize <= 0 ? 50 : pageSize, 1, 200);
        var (_, userId) = ActorIds();
        Guid? ownerFilter = null;
        if (!await IsDirectorAsync(tenantId, _context.MembershipId, ct))
        {
            var own = await CurrentSalespersonAsync(tenantId, userId, _context.MembershipId, ct);
            if (own is null) return new PagedResult<CrmDealDto>([], page, pageSize, 0);
            ownerFilter = own.Id;
        }
        var paged = await _deals.ListPagedAsync(tenantId, page, pageSize, normalizedStage, customerId, search, sortBy, sortDir, ownerFilter, ct);
        return await MapDealsAsync(tenantId, paged, ct);
    }

    public async Task<CrmDealDto> GetDealAsync(Guid tenantId, Guid id, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.DealsRead, resourceType: "CrmDeal", resourceId: id.ToString(), ct: ct);
        var (_, userId) = ActorIds();
        var deal = await GetAccessibleDealAsync(tenantId, userId, _context.MembershipId, id, ct);
        return await BuildDealDtoAsync(tenantId, deal, ct);
    }

    public async Task<CrmDealDto> UpdateDealAsync(Guid tenantId, Guid id, CrmDealUpdateRequest request, CancellationToken ct = default)
    {
        if (!string.IsNullOrWhiteSpace(request.Stage) && string.Equals(request.Stage.Trim(), "Won", StringComparison.OrdinalIgnoreCase))
            throw new ErpException(409, ErrorCodes.DealWonByAcceptanceOnly, "DEAL_WON_BY_ACCEPTANCE_ONLY: a deal can only become Won through quotation acceptance.");
        if (!string.IsNullOrWhiteSpace(request.Stage) && string.Equals(request.Stage.Trim(), "Lost", StringComparison.OrdinalIgnoreCase))
            return await MarkDealLostAsync(tenantId, id, new CrmDealLostRequest(request.LostReasonCode, request.LostReasonText), ct);
        await RequireAsync(tenantId, CrmPermissions.DealsUpdate, resourceType: "CrmDeal", resourceId: id.ToString(), ct: ct);
        var (_, userId) = ActorIds();
        var director = await IsDirectorAsync(tenantId, _context.MembershipId, ct);
        var own = director ? null : await CurrentSalespersonAsync(tenantId, userId, _context.MembershipId, ct);
        if (!string.IsNullOrWhiteSpace(request.Stage))
        {
            var requested = request.Stage.Trim();
            if (!new[] { "Open", "Won", "Lost" }.Contains(requested, StringComparer.OrdinalIgnoreCase))
                throw new ErpException(422, ErrorCodes.ValidationFailed, "Invalid stage value.", new { field = "stage" });
            if (string.Equals(requested, "Open", StringComparison.OrdinalIgnoreCase))
            {
                var probe = await _deals.GetByIdAsync(tenantId, id, ct) ?? throw NotFound();
                if (director || (own is not null && probe.OwnerSalespersonId == own.Id))
                {
                    if (probe.Stage == CrmConstants.DealStages.Lost) throw new ErpException(409, ErrorCodes.ReopenNotAllowed, "REOPEN_NOT_ALLOWED: Lost deals are final in v1.");
                    if (probe.Stage == CrmConstants.DealStages.Won) throw new ErpException(409, ErrorCodes.DealAlreadyClosed, "DEAL_ALREADY_CLOSED: Won deals are final.");
                }
            }
        }
        return await _uow.ExecuteInTransactionAsync(async token =>
        {
            var deal = await _deals.GetByIdForUpdateAsync(tenantId, id, token) ?? throw NotFound();
            if (!director && (own is null || deal.OwnerSalespersonId != own.Id)) throw NotFound();
            if (deal.Stage == CrmConstants.DealStages.Lost) throw new ErpException(409, ErrorCodes.ReopenNotAllowed, "REOPEN_NOT_ALLOWED: Lost deals are final in v1.");
            if (deal.Stage == CrmConstants.DealStages.Won) throw new ErpException(409, ErrorCodes.DealAlreadyClosed, "DEAL_ALREADY_CLOSED: Won deals are final.");
            var before = await BuildDealDtoAsync(tenantId, deal, token);
            if (request.CustomerId.HasValue && request.CustomerId.Value != deal.CustomerId)
            {
                var customer = await _customers.GetByIdAsync(tenantId, request.CustomerId.Value, token);
                if (customer is null || !customer.IsActive) throw new ErpException(422, ErrorCodes.ValidationFailed, "Active customerId is required.", new { field = "customerId" });
                deal.CustomerId = customer.Id;
            }
            if (request.ExpectedAmount.HasValue)
            {
                if (request.ExpectedAmount.Value < 0) throw new ErpException(422, ErrorCodes.ValidationFailed, "expectedAmount must be non-negative.", new { field = "expectedAmount" });
                deal.ExpectedAmount = decimal.Round(request.ExpectedAmount.Value, 2, MidpointRounding.AwayFromZero);
            }
            if (request.Title is not null) deal.Title = Optional(request.Title, 256, "title");
            if (request.Notes is not null) deal.Notes = Optional(request.Notes, 1000, "notes");
            if (request.ExpectedCloseDate.HasValue) deal.ExpectedCloseDate = request.ExpectedCloseDate;
            deal.UpdatedAtUtc = _clock.UtcNow;
            await _deals.UpdateAsync(deal, token);
            await _uow.SaveChangesAsync(token);
            var after = await BuildDealDtoAsync(tenantId, deal, token);
            await AppendAuditAsync(tenantId, "crm.deal.update", "CrmDeal", deal.Id, new { before, after }, userId, token);
            return after;
        }, ct);
    }

    public async Task<CrmDealDto> MarkDealLostAsync(Guid tenantId, Guid id, CrmDealLostRequest request, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.DealsMarkLost, resourceType: "CrmDeal", resourceId: id.ToString(), ct: ct);
        var (reasonCode, reasonText) = CrmLostReasonPolicy.Validate(request.ReasonCode, request.ReasonText);
        if (reasonText is not null && reasonText.Length > 512)
            throw new ErpException(422, ErrorCodes.ValidationFailed, "reasonText exceeds 512 characters.", new { field = "reasonText" });
        var (_, userId) = ActorIds();
        var director = await IsDirectorAsync(tenantId, _context.MembershipId, ct);
        var own = director ? null : await CurrentSalespersonAsync(tenantId, userId, _context.MembershipId, ct);
        return await _uow.ExecuteInTransactionAsync(async token =>
        {
            var deal = await _deals.GetByIdForUpdateAsync(tenantId, id, token) ?? throw NotFound();
            if (!director && (own is null || deal.OwnerSalespersonId != own.Id)) throw NotFound();
            if (deal.Stage == CrmConstants.DealStages.Lost) throw new ErpException(409, ErrorCodes.ReopenNotAllowed, "REOPEN_NOT_ALLOWED: deal is already Lost.");
            if (deal.Stage != CrmConstants.DealStages.Open) throw new ErpException(409, ErrorCodes.DealAlreadyClosed, "DEAL_ALREADY_CLOSED: deal is no longer Open.");
            var before = new { deal.Stage, deal.ExpectedAmount, deal.OwnerSalespersonId };
            var now = _clock.UtcNow;
            var quotes = await _quotations.ListByDealAsync(tenantId, deal.Id, token);
            foreach (var quote in quotes)
            {
                if (quote.Status == CrmConstants.QuotationStatuses.Sent)
                {
                    quote.Status = CrmConstants.QuotationStatuses.Withdrawn;
                    quote.WithdrawnAtUtc = now; quote.WithdrawnByUserId = userId; quote.WithdrawalReason = "DealLost";
                    quote.UpdatedAtUtc = now;
                    await _quotations.UpdateAsync(quote, token);
                    await AppendAuditAsync(tenantId, "crm.quotation.withdraw", "CrmQuotation", quote.Id, new { reason = "DealLost", dealId = deal.Id, previousStatus = CrmConstants.QuotationStatuses.Sent }, userId, token);
                }
                else if (quote.Status == CrmConstants.QuotationStatuses.Draft)
                {
                    quote.Status = CrmConstants.QuotationStatuses.Cancelled;
                    quote.CancelledAtUtc = now; quote.CancelReason = "DealLost";
                    quote.UpdatedAtUtc = now;
                    await _quotations.UpdateAsync(quote, token);
                    await AppendAuditAsync(tenantId, "crm.quotation.cancel", "CrmQuotation", quote.Id, new { reason = "DealLost", dealId = deal.Id, previousStatus = CrmConstants.QuotationStatuses.Draft }, userId, token);
                }
            }
            deal.Stage = CrmConstants.DealStages.Lost;
            deal.LostAtUtc = now; deal.LostByUserId = userId; deal.LostReasonCode = reasonCode; deal.LostReasonText = reasonText;
            deal.UpdatedAtUtc = now;
            await _deals.UpdateAsync(deal, token);
            await _uow.SaveChangesAsync(token);
            await AppendAuditAsync(tenantId, "crm.deal.lost", "CrmDeal", deal.Id, new { before, after = new { deal.Stage, deal.LostAtUtc, deal.LostByUserId, deal.LostReasonCode, deal.LostReasonText }, cancelledQuotations = quotes.Count(q => q.Status is CrmConstants.QuotationStatuses.Withdrawn or CrmConstants.QuotationStatuses.Cancelled) }, userId, token);
            return await BuildDealDtoAsync(tenantId, deal, token);
        }, ct);
    }

    public async Task<CrmDealDto> ReassignDealAsync(Guid tenantId, Guid id, CrmDealReassignRequest request, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.DealsReassign, resourceType: "CrmDeal", resourceId: id.ToString(), ct: ct);
        var (_, userId) = ActorIds();
        if (!await IsDirectorAsync(tenantId, _context.MembershipId, ct))
            throw new ErpException(403, ErrorCodes.Forbidden, "Sales Director role is required to reassign a deal.");
        if (!request.OwnerSalespersonId.Equals(Guid.Empty))
        {
            var target = await _salespeople.GetByIdAsync(tenantId, request.OwnerSalespersonId, ct);
            if (target is null) throw new ErpException(422, ErrorCodes.ValidationFailed, "ownerSalespersonId was not found.", new { field = "ownerSalespersonId" });
            if (!target.IsActive) throw new ErpException(422, ErrorCodes.OwnerInactive, "OWNER_INACTIVE: cannot reassign to an inactive salesperson.", new { field = "ownerSalespersonId" });
        }
        else throw new ErpException(422, ErrorCodes.ValidationFailed, "ownerSalespersonId is required.", new { field = "ownerSalespersonId" });
        var reassignReason = Required(request.Reason, "reason", 1000);
        return await _uow.ExecuteInTransactionAsync(async token =>
        {
            var deal = await _deals.GetByIdForUpdateAsync(tenantId, id, token) ?? throw NotFound();
            if (deal.Stage == CrmConstants.DealStages.Lost) throw new ErpException(409, ErrorCodes.ReopenNotAllowed, "REOPEN_NOT_ALLOWED: Lost deals are final in v1.");
            if (deal.Stage != CrmConstants.DealStages.Open) throw new ErpException(409, ErrorCodes.DealAlreadyClosed, "DEAL_ALREADY_CLOSED: deal is no longer Open.");
            var previousOwner = deal.OwnerSalespersonId;
            deal.OwnerSalespersonId = request.OwnerSalespersonId;
            deal.UpdatedAtUtc = _clock.UtcNow;
            await _deals.UpdateAsync(deal, token);
            await _uow.SaveChangesAsync(token);
            await AppendAuditAsync(tenantId, "crm.deal.reassign", "CrmDeal", deal.Id, new { before = new { ownerSalespersonId = previousOwner }, after = new { ownerSalespersonId = deal.OwnerSalespersonId }, reason = reassignReason }, userId, token);
            return await BuildDealDtoAsync(tenantId, deal, token);
        }, ct);
    }

    public async Task<IReadOnlyList<CrmQuotationVersionDto>> GetDealQuotationsAsync(Guid tenantId, Guid dealId, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.QuotationsRead, resourceType: "CrmDeal", resourceId: dealId.ToString(), ct: ct);
        var (_, userId) = ActorIds();
        var deal = await GetAccessibleDealAsync(tenantId, userId, _context.MembershipId, dealId, ct);
        var quotes = await _quotations.ListByDealAsync(tenantId, deal.Id, ct);
        return quotes.Select(ToVersionDto).ToList();
    }

    public async Task<IReadOnlyList<CrmQuotationDto>> GetDealQuotationDetailsAsync(Guid tenantId, Guid dealId, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.QuotationsRead, resourceType: "CrmDeal", resourceId: dealId.ToString(), ct: ct);
        var (_, userId) = ActorIds();
        var deal = await GetAccessibleDealAsync(tenantId, userId, _context.MembershipId, dealId, ct);
        var quotes = await _quotations.ListByDealAsync(tenantId, deal.Id, ct);
        var result = new List<CrmQuotationDto>();
        foreach (var q in quotes) result.Add(await BuildQuotationDtoAsync(tenantId, q, deal, ct));
        return result;
    }

    private static CrmQuotationVersionDto ToVersionDto(CrmQuotation q) => new(
        q.Id, q.DealId, q.VersionNumber, q.Status, q.ApprovalStatus, q.TotalAmount, q.Currency, q.SentAtUtc, q.ValidUntilUtc,
        q.AcceptedAtUtc, q.RejectedAtUtc, q.RejectionNote, q.WithdrawnAtUtc, q.WithdrawalReason, q.ExpiredAtUtc, q.CancelledAtUtc,
        q.CancelReason, q.LastApprovalInvalidated, q.ContentHash);
}
