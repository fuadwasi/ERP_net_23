using Erp.Application;
using Erp.Domain.Entities;

namespace Erp.Modules.Crm.Application;

public sealed partial class CrmService
{
    private async Task<Role?> FindDirectorRoleAsync(CancellationToken ct)
    {
        var role = await _roles.GetByCodeAsync(null, CrmConstants.RoleCodes.SalesDirector, ct);
        if (role is not null) return role;
        var all = await _roles.ListAsync(null, ct);
        return all.FirstOrDefault(r => string.Equals(r.Code, CrmConstants.RoleCodes.SalesDirector, StringComparison.OrdinalIgnoreCase));
    }

    private async Task<bool> HasOtherActiveSalesDirectorAsync(Guid tenantId, Guid requesterUserId, CancellationToken ct)
    {
        var role = await FindDirectorRoleAsync(ct);
        if (role is null) return false;
        var assignments = await _assignments.ListByTenantAsync(tenantId, ct);
        foreach (var assignment in assignments.Where(a => a.RoleId == role.Id))
        {
            var membership = await _memberships.GetByIdAsync(assignment.MembershipId, ct);
            if (membership is { Status: Statuses.MembershipActive } && membership.TenantId == tenantId && membership.UserId != requesterUserId)
                return true;
        }
        return false;
    }

    private async Task NotifyDirectorsAsync(Guid tenantId, Guid? excludeUserId, CrmQuotation quotation, CrmDeal deal, decimal amount, string dedupeKey, Guid? actorUserId, CancellationToken ct)
    {
        var role = await FindDirectorRoleAsync(ct);
        if (role is null) return;
        var assignments = await _assignments.ListByTenantAsync(tenantId, ct);
        var notified = new HashSet<Guid>();
        foreach (var assignment in assignments.Where(a => a.RoleId == role.Id))
        {
            var membership = await _memberships.GetByIdAsync(assignment.MembershipId, ct);
            if (membership is not { Status: Statuses.MembershipActive } || membership.TenantId != tenantId) continue;
            if (excludeUserId.HasValue && membership.UserId == excludeUserId.Value) continue;
            if (!notified.Add(membership.UserId)) continue;
            await NotifyAsync(tenantId, membership.UserId, "CrmApprovalRequested",
                "crm.notification.approvalRequested.title", "crm.notification.approvalRequested.body",
                new Dictionary<string, string>
                {
                    ["quote"] = $"{deal.DealNumber}-v{quotation.VersionNumber}",
                    ["deal"] = deal.DealNumber,
                    ["amount"] = CrmCurrencyFormatter.FormatLakh(amount),
                    ["version"] = quotation.VersionNumber.ToString()
                },
                $"/crm/deals/{deal.Id}/quotations/{quotation.Id}", dedupeKey, actorUserId, ct);
        }
    }

    public async Task<CrmQuotationDto> SubmitForApprovalAsync(Guid tenantId, Guid quotationId, CrmQuotationSubmitRequest? request, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.QuotationsManage, resourceType: "CrmQuotation", resourceId: quotationId.ToString(), ct: ct);
        var (_, userId) = ActorIds();
        var director = await IsDirectorAsync(tenantId, _context.MembershipId, ct);
        var own = director ? null : await CurrentSalespersonAsync(tenantId, userId, _context.MembershipId, ct);
        return await _uow.ExecuteInTransactionAsync(async token =>
        {
            var quotation = await _quotations.GetByIdForUpdateAsync(tenantId, quotationId, token) ?? throw NotFound();
            var deal = await _deals.GetByIdAsync(tenantId, quotation.DealId, token) ?? throw NotFound();
            if (!director && (own is null || deal.OwnerSalespersonId != own.Id)) throw NotFound();
            CrmStatePolicy.EnsureDraft(quotation);
            if (deal.Stage != CrmConstants.DealStages.Open) throw new ErpException(409, ErrorCodes.DealAlreadyClosed, "DEAL_ALREADY_CLOSED: a quotation can only be submitted for an Open deal.");
            if (quotation.ApprovalStatus == CrmConstants.ApprovalStatuses.Pending)
                throw new ErpException(409, ErrorCodes.ApprovalPending, "APPROVAL_PENDING: approval is already pending for this quotation.");
            var lines = await _quotations.ListLinesAsync(tenantId, quotation.Id, token);
            ApplyQuotationCalculations(quotation, lines);
            var now = _clock.UtcNow;
            await _quotations.AddApprovalAsync(new CrmQuotationApproval
            {
                TenantId = tenantId,
                QuotationId = quotation.Id,
                ContentHash = quotation.ContentHash ?? string.Empty,
                RequestedByUserId = userId,
                RequestedAtUtc = now,
                Decision = "Pending"
            }, token);
            quotation.ApprovalStatus = CrmConstants.ApprovalStatuses.Pending;
            quotation.LastApprovalInvalidated = false;
            quotation.UpdatedAtUtc = now;
            await _quotations.UpdateAsync(quotation, token);
            await _uow.SaveChangesAsync(token);
            await NotifyDirectorsAsync(tenantId, userId, quotation, deal, quotation.TotalAmount, $"approval-request:{quotation.Id}:{quotation.ContentHash}", userId, token);
            await _uow.SaveChangesAsync(token);
            await AppendAuditAsync(tenantId, "crm.quotation.submit_approval", "CrmQuotation", quotation.Id, new
            {
                quotation.ContentHash,
                quotation.TotalAmount,
                quotation.VersionNumber,
                dealId = deal.Id,
                comment = Optional(request?.Comment, 1000, "comment")
            }, userId, token);
            return await BuildQuotationDtoAsync(tenantId, quotation, deal, token);
        }, ct);
    }

    public async Task<CrmQuotationDto> ApproveAsync(Guid tenantId, Guid quotationId, CrmApprovalDecisionRequest? request, string? idempotencyKey = null, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.QuotationsApprove, resourceType: "CrmQuotation", resourceId: quotationId.ToString(), ct: ct);
        var (_, userId) = ActorIds();
        request ??= new CrmApprovalDecisionRequest();
        if (request.Comment is not null && request.Comment.Trim().Length > 1000)
            throw new ErpException(422, ErrorCodes.ValidationFailed, "comment exceeds 1000 characters.", new { field = "comment" });
        var requestHash = Sha256($"approve|{quotationId:D}|{request.Comment}|{request.ExpectedContentHash}");
        return await ExecuteIdempotentTransactionalAsync(tenantId, userId, idempotencyKey, "approve", requestHash, async token =>
        {
            var quotation = await _quotations.GetByIdForUpdateAsync(tenantId, quotationId, token) ?? throw NotFound();
            var deal = await _deals.GetByIdAsync(tenantId, quotation.DealId, token) ?? throw NotFound();
            CrmStatePolicy.EnsureDraft(quotation);
            if (deal.Stage != CrmConstants.DealStages.Open) throw new ErpException(409, ErrorCodes.DealAlreadyClosed, "DEAL_ALREADY_CLOSED: deal is not Open.");
            var pending = await _quotations.GetLatestPendingApprovalAsync(tenantId, quotation.Id, token);
            if (pending is null || quotation.ApprovalStatus != CrmConstants.ApprovalStatuses.Pending)
                throw new ErpException(409, ErrorCodes.ApprovalStale, "APPROVAL_STALE: no pending approval matches this quotation.");
            if (!string.Equals(pending.ContentHash, quotation.ContentHash, StringComparison.Ordinal) ||
                (!string.IsNullOrWhiteSpace(request.ExpectedContentHash) && !string.Equals(request.ExpectedContentHash, quotation.ContentHash, StringComparison.Ordinal)))
                throw new ErpException(409, ErrorCodes.ApprovalStale, "APPROVAL_STALE: quotation content changed after submission or approval hash is stale.");
            var isCreator = quotation.CreatedByUserId == userId || (quotation.CreatedByUserId == null && pending.RequestedByUserId == userId);
            var selfOverride = false;
            if (isCreator)
            {
                var allow = await GetBoolSettingAsync(tenantId, "Crm:Approval:AllowSelfApprovalForSoleDirector", false, token);
                var hasOther = await HasOtherActiveSalesDirectorAsync(tenantId, userId, token);
                if (!allow || hasOther)
                    throw new ErpException(403, ErrorCodes.ApproverIsCreator, "APPROVER_IS_CREATOR: the Director cannot approve a quotation they created.");
                if (string.IsNullOrWhiteSpace(request.Comment))
                    throw new ErpException(422, ErrorCodes.ValidationFailed, "An explicit reason/comment is required for sole-director self-approval.", new { field = "comment" });
                selfOverride = true;
            }
            var now = _clock.UtcNow;
            pending.Decision = "Approved"; pending.DecidedByUserId = userId; pending.DecidedAtUtc = now;
            pending.Comment = string.IsNullOrWhiteSpace(request.Comment) ? pending.Comment : request.Comment!.Trim();
            var approvedLabel = (await LocalizeForUserAsync(tenantId, pending.RequestedByUserId, "crm.decision.approved", token)).Text;
            await _quotations.UpdateApprovalAsync(pending, token);
            quotation.ApprovalStatus = CrmConstants.ApprovalStatuses.Approved;
            quotation.LastApprovalInvalidated = false;
            quotation.UpdatedAtUtc = now; quotation.UpdatedByUserId = userId;
            await _quotations.UpdateAsync(quotation, token);
            await _uow.SaveChangesAsync(token);
            await NotifyAsync(tenantId, pending.RequestedByUserId, "CrmApprovalDecided",
                "crm.notification.approvalDecided.title", "crm.notification.approvalDecided.body",
                new Dictionary<string, string>
                {
                    ["quote"] = $"{deal.DealNumber}-v{quotation.VersionNumber}",
                    ["deal"] = deal.DealNumber,
                    ["decision"] = approvedLabel,
                    ["comment"] = pending.Comment ?? string.Empty
                },
                $"/crm/deals/{deal.Id}/quotations/{quotation.Id}", $"approval-decided:{pending.Id}", userId, token);
            await _uow.SaveChangesAsync(token);
            await AppendAuditAsync(tenantId, "crm.quotation.approve", "CrmQuotation", quotation.Id, new
            {
                quotation.ContentHash,
                quotation.TotalAmount,
                quotation.VersionNumber,
                approvalId = pending.Id,
                approverUserId = userId,
                requesterUserId = pending.RequestedByUserId,
                comment = pending.Comment,
                selfApprovalOverride = selfOverride
            }, userId, token);
            return await BuildQuotationDtoAsync(tenantId, quotation, deal, token);
        }, ct);
    }

    public async Task<CrmQuotationDto> RejectApprovalAsync(Guid tenantId, Guid quotationId, CrmApprovalDecisionRequest? request, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.QuotationsApprove, resourceType: "CrmQuotation", resourceId: quotationId.ToString(), ct: ct);
        var (_, userId) = ActorIds();
        if (request is null || string.IsNullOrWhiteSpace(request.Comment))
            throw new ErpException(422, ErrorCodes.ValidationFailed, "A rejection comment is required.", new { field = "comment" });
        var rejectionComment = Required(request.Comment, "comment", 1000);
        return await _uow.ExecuteInTransactionAsync(async token =>
        {
            var quotation = await _quotations.GetByIdForUpdateAsync(tenantId, quotationId, token) ?? throw NotFound();
            var deal = await _deals.GetByIdAsync(tenantId, quotation.DealId, token) ?? throw NotFound();
            CrmStatePolicy.EnsureDraft(quotation);
            var pending = await _quotations.GetLatestPendingApprovalAsync(tenantId, quotation.Id, token);
            if (pending is null || quotation.ApprovalStatus != CrmConstants.ApprovalStatuses.Pending)
                throw new ErpException(409, ErrorCodes.ApprovalStale, "APPROVAL_STALE: no pending approval matches this quotation.");
            if (!string.Equals(pending.ContentHash, quotation.ContentHash, StringComparison.Ordinal))
                throw new ErpException(409, ErrorCodes.ApprovalStale, "APPROVAL_STALE: quotation content changed after submission.");
            if (!string.IsNullOrWhiteSpace(request.ExpectedContentHash) && !string.Equals(request.ExpectedContentHash, quotation.ContentHash, StringComparison.Ordinal))
                throw new ErpException(409, ErrorCodes.ApprovalStale, "APPROVAL_STALE: approval hash is stale.");
            var now = _clock.UtcNow;
            pending.Decision = "Rejected"; pending.DecidedByUserId = userId; pending.DecidedAtUtc = now; pending.Comment = rejectionComment;
            var rejectedLabel = (await LocalizeForUserAsync(tenantId, pending.RequestedByUserId, "crm.decision.rejected", token)).Text;
            await _quotations.UpdateApprovalAsync(pending, token);
            quotation.ApprovalStatus = CrmConstants.ApprovalStatuses.Rejected;
            quotation.LastApprovalInvalidated = false;
            quotation.UpdatedAtUtc = now; quotation.UpdatedByUserId = userId;
            await _quotations.UpdateAsync(quotation, token);
            await _uow.SaveChangesAsync(token);
            await NotifyAsync(tenantId, pending.RequestedByUserId, "CrmApprovalDecided",
                "crm.notification.approvalDecided.title", "crm.notification.approvalDecided.body",
                new Dictionary<string, string>
                {
                    ["quote"] = $"{deal.DealNumber}-v{quotation.VersionNumber}",
                    ["deal"] = deal.DealNumber,
                    ["decision"] = rejectedLabel,
                    ["comment"] = pending.Comment
                },
                $"/crm/deals/{deal.Id}/quotations/{quotation.Id}", $"approval-decided:{pending.Id}", userId, token);
            await _uow.SaveChangesAsync(token);
            await AppendAuditAsync(tenantId, "crm.quotation.reject_approval", "CrmQuotation", quotation.Id, new
            {
                quotation.ContentHash,
                quotation.VersionNumber,
                approvalId = pending.Id,
                approverUserId = userId,
                requesterUserId = pending.RequestedByUserId,
                comment = pending.Comment
            }, userId, token);
            return await BuildQuotationDtoAsync(tenantId, quotation, deal, token);
        }, ct);
    }

    public async Task<CrmQuotationDto> SendAsync(Guid tenantId, Guid quotationId, string? idempotencyKey = null, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.QuotationsManage, resourceType: "CrmQuotation", resourceId: quotationId.ToString(), ct: ct);
        var (_, userId) = ActorIds();
        var director = await IsDirectorAsync(tenantId, _context.MembershipId, ct);
        var own = director ? null : await CurrentSalespersonAsync(tenantId, userId, _context.MembershipId, ct);
        var requestHash = Sha256($"send|{quotationId:D}");
        return await ExecuteIdempotentTransactionalAsync(tenantId, userId, idempotencyKey, "send", requestHash, async token =>
        {
            var quotation = await _quotations.GetByIdForUpdateAsync(tenantId, quotationId, token) ?? throw NotFound();
            var deal = await _deals.GetByIdAsync(tenantId, quotation.DealId, token) ?? throw NotFound();
            if (!director && (own is null || deal.OwnerSalespersonId != own.Id)) throw NotFound();
            CrmStatePolicy.EnsureDraft(quotation);
            if (deal.Stage != CrmConstants.DealStages.Open) throw new ErpException(409, ErrorCodes.DealAlreadyClosed, "DEAL_ALREADY_CLOSED: a quotation can only be sent for an Open deal.");
            var lines = await _quotations.ListLinesAsync(tenantId, quotation.Id, token);
            if (lines.Count == 0) throw new ErpException(422, ErrorCodes.QuotationNoLines, "QUOTATION_NO_LINES: add at least one line before sending.");
            ApplyQuotationCalculations(quotation, lines);
            var threshold = await ThresholdAsync(tenantId, token);
            var latestApproval = await _quotations.GetLatestApprovalAsync(tenantId, quotation.Id, token);
            var approvalHash = latestApproval is { Decision: "Approved" } ? latestApproval.ContentHash : null;
            CrmApprovalPolicy.EnsureSendAllowed(quotation.TotalAmount, threshold, quotation.ApprovalStatus, quotation.LastApprovalInvalidated, approvalHash, quotation.ContentHash);
            var validityDays = await ValidityDaysAsync(tenantId, token);
            var now = _clock.UtcNow;
            quotation.Status = CrmConstants.QuotationStatuses.Sent;
            quotation.SentAtUtc = now; quotation.SentByUserId = userId;
            quotation.ValidUntilUtc = CrmValidityPolicy.ComputeValidUntil(now, validityDays);
            quotation.UpdatedAtUtc = now; quotation.UpdatedByUserId = userId;
            await _quotations.UpdateAsync(quotation, token);
            await _uow.SaveChangesAsync(token);
            await AppendAuditAsync(tenantId, "crm.quotation.send", "CrmQuotation", quotation.Id, new
            {
                before = new { status = CrmConstants.QuotationStatuses.Draft },
                after = new { quotation.Status, quotation.SentAtUtc, quotation.ValidUntilUtc, quotation.TotalAmount, quotation.ContentHash, validityDays }
            }, userId, token);
            return await BuildQuotationDtoAsync(tenantId, quotation, deal, token);
        }, ct);
    }

    public async Task<CrmQuotationDto> RejectQuotationAsync(Guid tenantId, Guid quotationId, CrmRejectQuotationRequest? request, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.QuotationsManage, resourceType: "CrmQuotation", resourceId: quotationId.ToString(), ct: ct);
        if (request is null || string.IsNullOrWhiteSpace(request.Note))
            throw new ErpException(422, ErrorCodes.ValidationFailed, "A rejection note is required.", new { field = "note" });
        var rejectionNote = Required(request.Note, "note", 1000);
        var (_, userId) = ActorIds();
        var director = await IsDirectorAsync(tenantId, _context.MembershipId, ct);
        var own = director ? null : await CurrentSalespersonAsync(tenantId, userId, _context.MembershipId, ct);
        return await _uow.ExecuteInTransactionAsync(async token =>
        {
            var quotation = await _quotations.GetByIdForUpdateAsync(tenantId, quotationId, token) ?? throw NotFound();
            var deal = await _deals.GetByIdAsync(tenantId, quotation.DealId, token) ?? throw NotFound();
            if (!director && (own is null || deal.OwnerSalespersonId != own.Id)) throw NotFound();
            CrmStatePolicy.EnsureSent(quotation);
            var now = _clock.UtcNow;
            quotation.Status = CrmConstants.QuotationStatuses.Rejected;
            quotation.RejectedAtUtc = now; quotation.RejectedByUserId = userId; quotation.RejectionNote = rejectionNote;
            quotation.UpdatedAtUtc = now; quotation.UpdatedByUserId = userId;
            await _quotations.UpdateAsync(quotation, token);
            await _uow.SaveChangesAsync(token);
            await AppendAuditAsync(tenantId, "crm.quotation.reject", "CrmQuotation", quotation.Id, new { before = new { status = CrmConstants.QuotationStatuses.Sent }, after = new { quotation.Status, quotation.RejectedAtUtc, quotation.RejectedByUserId, quotation.RejectionNote } }, userId, token);
            return await BuildQuotationDtoAsync(tenantId, quotation, deal, token);
        }, ct);
    }

    public async Task<CrmQuotationDto> WithdrawAsync(Guid tenantId, Guid quotationId, CrmWithdrawRequest? request, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.QuotationsManage, resourceType: "CrmQuotation", resourceId: quotationId.ToString(), ct: ct);
        if (request is null || string.IsNullOrWhiteSpace(request.Reason))
            throw new ErpException(422, ErrorCodes.ValidationFailed, "A withdrawal reason is required.", new { field = "reason" });
        var withdrawalReason = Required(request.Reason, "reason", 1000);
        var (_, userId) = ActorIds();
        var director = await IsDirectorAsync(tenantId, _context.MembershipId, ct);
        var own = director ? null : await CurrentSalespersonAsync(tenantId, userId, _context.MembershipId, ct);
        return await _uow.ExecuteInTransactionAsync(async token =>
        {
            var quotation = await _quotations.GetByIdForUpdateAsync(tenantId, quotationId, token) ?? throw NotFound();
            var deal = await _deals.GetByIdAsync(tenantId, quotation.DealId, token) ?? throw NotFound();
            if (!director && (own is null || deal.OwnerSalespersonId != own.Id)) throw NotFound();
            CrmStatePolicy.EnsureSent(quotation);
            if (deal.Stage != CrmConstants.DealStages.Open) throw new ErpException(409, ErrorCodes.DealAlreadyClosed, "DEAL_ALREADY_CLOSED: deal is not Open.");
            var now = _clock.UtcNow;
            quotation.Status = CrmConstants.QuotationStatuses.Withdrawn;
            quotation.WithdrawnAtUtc = now; quotation.WithdrawnByUserId = userId; quotation.WithdrawalReason = withdrawalReason;
            quotation.UpdatedAtUtc = now; quotation.UpdatedByUserId = userId;
            await _quotations.UpdateAsync(quotation, token);
            await _uow.SaveChangesAsync(token);
            await AppendAuditAsync(tenantId, "crm.quotation.withdraw", "CrmQuotation", quotation.Id, new { before = new { status = CrmConstants.QuotationStatuses.Sent }, after = new { quotation.Status, quotation.WithdrawnAtUtc, quotation.WithdrawnByUserId, quotation.WithdrawalReason } }, userId, token);
            return await BuildQuotationDtoAsync(tenantId, quotation, deal, token);
        }, ct);
    }

    public async Task<IReadOnlyList<CrmQuotationSummaryDto>> ListExpiringAsync(Guid tenantId, int? days = null, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.QuotationsRead, ct: ct);
        var windowDays = days.HasValue && days.Value > 0 ? days.Value : await ExpiringSoonDaysAsync(tenantId, ct);
        var now = _clock.UtcNow;
        var until = now.AddDays(windowDays);
        var (_, userId) = ActorIds();
        Guid? ownerFilter = null;
        if (!await IsDirectorAsync(tenantId, _context.MembershipId, ct))
        {
            var own = await CurrentSalespersonAsync(tenantId, userId, _context.MembershipId, ct);
            if (own is null) return [];
            ownerFilter = own.Id;
        }
        var quotes = await _quotations.ListExpiringAsync(tenantId, now, until, ownerFilter, ct);
        var deals = (await _deals.ListAllAsync(tenantId, ct)).ToDictionary(x => x.Id);
        var customers = (await _customers.ListAsync(tenantId, null, true, ct)).ToDictionary(x => x.Id);
        return quotes.Select(q =>
        {
            deals.TryGetValue(q.DealId, out var d);
            var c = d is not null ? customers.GetValueOrDefault(d.CustomerId) : null;
            return new CrmQuotationSummaryDto(q.Id, q.DealId, d?.DealNumber, c?.Name, d?.OwnerSalespersonId, q.VersionNumber, q.Status, q.ApprovalStatus, q.TotalAmount, q.Currency, q.SentAtUtc, q.ValidUntilUtc, q.AcceptedAtUtc, q.RejectedAtUtc, q.ExpiredAtUtc, q.CreatedAtUtc, q.UpdatedAtUtc, q.ContentHash);
        }).ToList();
    }

    public async Task<IReadOnlyList<CrmQuotationDto>> GetPendingApprovalsAsync(Guid tenantId, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.QuotationsApprove, ct: ct);
        var quotes = await _quotations.ListPendingApprovalsAsync(tenantId, ct);
        var deals = (await _deals.ListAllAsync(tenantId, ct)).ToDictionary(x => x.Id);
        var result = new List<CrmQuotationDto>();
        foreach (var q in quotes)
            result.Add(await BuildQuotationDtoAsync(tenantId, q, deals.GetValueOrDefault(q.DealId), ct));
        return result;
    }

    public async Task<CrmExpirySweepResult> RunExpirySweepAsync(Guid tenantId, CancellationToken ct = default)
    {
        var now = _clock.UtcNow;
        var expired = 0;
        var due = await _quotations.ListDueForExpiryAsync(tenantId, now, ct);
        foreach (var dueQuote in due)
        {
            var changed = await _uow.ExecuteInTransactionAsync(async token =>
            {
                var quotation = await _quotations.GetByIdForUpdateAsync(tenantId, dueQuote.Id, token);
                if (quotation is null || quotation.Status != CrmConstants.QuotationStatuses.Sent || quotation.ValidUntilUtc is null || quotation.ValidUntilUtc > _clock.UtcNow)
                    return false;
                var at = _clock.UtcNow;
                quotation.Status = CrmConstants.QuotationStatuses.Expired;
                quotation.ExpiredAtUtc = at;
                quotation.UpdatedAtUtc = at;
                await _quotations.UpdateAsync(quotation, token);
                await _uow.SaveChangesAsync(token);
                await _appendSystemAuditAsync(tenantId, "crm.quotation.expire", "CrmQuotation", quotation.Id, new { quotation.ValidUntilUtc, quotation.ExpiredAtUtc, quotation.Status }, token);
                return true;
            }, ct);
            if (changed) expired++;
        }

        var notices = 0;
        var windowDays = await ExpiringSoonDaysAsync(tenantId, ct);
        var expiring = await _quotations.ListExpiringAsync(tenantId, now, now.AddDays(windowDays), null, ct);
        foreach (var q in expiring)
        {
            var dedupe = $"expiry-soon:{q.Id:D}";
            if (await _notices.ExistsAsync(tenantId, dedupe, ct)) continue;
            var deal = await _deals.GetByIdAsync(tenantId, q.DealId, ct);
            if (deal is null) continue;
            var owner = await _salespeople.GetByIdAsync(tenantId, deal.OwnerSalespersonId, ct);
            if (owner?.UserId is not { } ownerUserId) continue;
            var ownerLocale = await ResolveRecipientLocaleAsync(tenantId, ownerUserId, ct);
            await NotifyAsync(tenantId, ownerUserId, "CrmExpirySoon",
                "crm.notification.expirySoon.title", "crm.notification.expirySoon.body",
                new Dictionary<string, string>
                {
                    ["quote"] = $"{deal.DealNumber}-v{q.VersionNumber}",
                    ["deal"] = deal.DealNumber,
                    ["validUntil"] = q.ValidUntilUtc.HasValue ? _formatter.FormatDate(q.ValidUntilUtc.Value, ownerLocale) : string.Empty,
                    ["amount"] = CrmCurrencyFormatter.FormatLakh(q.TotalAmount)
                },
                $"/crm/deals/{deal.Id}/quotations/{q.Id}", dedupe, null, ct);
            await _notices.AddAsync(new CrmNoticeLog
            {
                TenantId = tenantId,
                QuotationId = q.Id,
                NoticeType = "ExpirySoon",
                DedupeKey = dedupe,
                CreatedAtUtc = _clock.UtcNow
            }, ct);
            await _uow.SaveChangesAsync(ct);
            await _appendSystemAuditAsync(tenantId, "crm.quotation.expiry_notice", "CrmQuotation", q.Id, new { dedupe, q.ValidUntilUtc, ownerUserId }, ct);
            notices++;
        }
        return new CrmExpirySweepResult(expired, notices);
    }

    private async Task _appendSystemAuditAsync(Guid tenantId, string action, string resourceType, Guid resourceId, object? details, CancellationToken ct)
        => await _audit.AppendAsync(tenantId, action, resourceType, resourceId.ToString(), "Success", details, actorUserId: null, ct: ct);
}
