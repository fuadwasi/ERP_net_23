using Erp.Application;
using Erp.Domain.Entities;

namespace Erp.Modules.Crm.Application;

public sealed partial class CrmService
{
    public async Task<CrmQuotationDto> AcceptAsync(Guid tenantId, Guid quotationId, CrmAcceptRequest? request, string? idempotencyKey = null, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.QuotationsManage, resourceType: "CrmQuotation", resourceId: quotationId.ToString(), ct: ct);
        var (_, userId) = ActorIds();
        request ??= new CrmAcceptRequest(null, null, null, null);
        var requestHash = Sha256($"accept|{quotationId:D}|{request.EvidenceType}|{request.EvidenceReference}|{request.DocumentId}|{request.Channel}|{request.ExpectedContentHash}");
        var director = await IsDirectorAsync(tenantId, _context.MembershipId, ct);
        var own = director ? null : await CurrentSalespersonAsync(tenantId, userId, _context.MembershipId, ct);
        return await ExecuteIdempotentTransactionalAsync(tenantId, userId, idempotencyKey, "accept", requestHash, async token =>
        {
            var dealId = await _quotations.GetDealIdAsync(tenantId, quotationId, token) ?? throw NotFound();
            var deal = await _deals.GetByIdForUpdateAsync(tenantId, dealId, token) ?? throw NotFound();
            var quotation = await _quotations.GetByIdForUpdateAsync(tenantId, quotationId, token) ?? throw NotFound();
            if (!director && (own is null || deal.OwnerSalespersonId != own.Id)) throw NotFound();

            if (deal.Stage != CrmConstants.DealStages.Open || await _quotations.AnyAcceptedAsync(tenantId, deal.Id, token))
                throw new ErpException(409, ErrorCodes.DealAlreadyClosed, "DEAL_ALREADY_CLOSED: the deal is already Won or Lost.");
            var now = _clock.UtcNow;
            if (quotation.Status == CrmConstants.QuotationStatuses.Expired)
                throw new ErpException(409, ErrorCodes.QuotationExpired, "QUOTATION_EXPIRED: the quotation has expired.");
            if (quotation.Status != CrmConstants.QuotationStatuses.Sent)
                throw new ErpException(409, ErrorCodes.QuotationNotAcceptable, "QUOTATION_NOT_ACCEPTABLE: only a Sent quotation can be accepted.");
            if (quotation.ValidUntilUtc is null || now >= quotation.ValidUntilUtc.Value)
                throw new ErpException(409, ErrorCodes.QuotationExpired, "QUOTATION_EXPIRED: the quotation has expired.");
            if (!string.IsNullOrWhiteSpace(request.ExpectedContentHash) && !string.Equals(request.ExpectedContentHash, quotation.ContentHash, StringComparison.Ordinal))
                throw new ErpException(409, ErrorCodes.QuotationNotAcceptable, "QUOTATION_NOT_ACCEPTABLE: quotation content hash does not match.");

            var reference = Optional(request.EvidenceReference, 256, "evidenceReference");
            if (request.DocumentId.HasValue)
            {
                var document = await _documents.GetByIdAsync(request.DocumentId.Value, token);
                if (document is null && string.IsNullOrWhiteSpace(reference))
                    throw new ErpException(422, ErrorCodes.EvidenceRequired, "EVIDENCE_REQUIRED: evidence reference or uploaded document is required.", new { field = "evidenceReference" });
                if (document is not null && string.IsNullOrWhiteSpace(reference)) reference = document.FileName;
            }
            if (string.IsNullOrWhiteSpace(reference))
                throw new ErpException(422, ErrorCodes.EvidenceRequired, "EVIDENCE_REQUIRED: evidence reference or uploaded document is required.", new { field = "evidenceReference" });
            var channel = request.Channel?.Trim();
            if (string.IsNullOrWhiteSpace(channel) || !CrmConstants.AcceptanceChannels.Contains(channel, StringComparer.Ordinal))
                throw new ErpException(422, ErrorCodes.ValidationFailed, "channel must be one of SignedCopy, Email, PhoneNote, Other.", new { field = "channel" });
            var evidenceType = string.IsNullOrWhiteSpace(request.EvidenceType) ? channel : request.EvidenceType.Trim();
            if (!CrmConstants.AcceptanceChannels.Contains(evidenceType, StringComparer.Ordinal))
                throw new ErpException(422, ErrorCodes.ValidationFailed, "evidenceType must be one of SignedCopy, Email, PhoneNote, Other.", new { field = "evidenceType" });

            quotation.Status = CrmConstants.QuotationStatuses.Accepted;
            quotation.AcceptedAtUtc = now; quotation.AcceptedByUserId = userId;
            quotation.AcceptanceEvidenceRef = reference; quotation.AcceptanceChannel = channel;
            quotation.AcceptanceEvidenceType = evidenceType; quotation.AcceptanceDocumentId = request.DocumentId;
            quotation.UpdatedAtUtc = now; quotation.UpdatedByUserId = userId;
            await _quotations.UpdateAsync(quotation, token);
            await _quotations.AddEvidenceAsync(new CrmQuotationEvidence
            {
                TenantId = tenantId,
                QuotationId = quotation.Id,
                Type = evidenceType,
                Reference = reference!,
                DocumentId = request.DocumentId,
                RecordedByUserId = userId,
                RecordedAtUtc = now
            }, token);

            if (AcceptanceAfterQuotationUpdateHook is not null)
                await AcceptanceAfterQuotationUpdateHook(token);

            deal.Stage = CrmConstants.DealStages.Won;
            deal.WonAtUtc = now; deal.WonQuotationId = quotation.Id; deal.UpdatedAtUtc = now;
            await _deals.UpdateAsync(deal, token);

            var others = (await _quotations.ListByDealAsync(tenantId, deal.Id, token)).Where(q => q.Id != quotation.Id).ToList();
            var cancelled = new List<(Guid Id, string PreviousStatus)>();
            foreach (var other in others)
            {
                if (other.Status is CrmConstants.QuotationStatuses.Draft or CrmConstants.QuotationStatuses.Sent)
                {
                    cancelled.Add((other.Id, other.Status));
                    other.Status = CrmConstants.QuotationStatuses.Cancelled;
                    other.CancelledAtUtc = now; other.CancelReason = CrmConstants.CancelReasons.AcceptedOtherVersion;
                    other.UpdatedAtUtc = now;
                    await _quotations.UpdateAsync(other, token);
                }
            }
            await _uow.SaveChangesAsync(token);

            var owner = await _salespeople.GetByIdAsync(tenantId, deal.OwnerSalespersonId, token);
            if (owner?.UserId is { } ownerUserId)
            {
                await NotifyAsync(tenantId, ownerUserId, "CrmDealWon",
                    "crm.notification.dealWon.title", "crm.notification.dealWon.body",
                    new Dictionary<string, string>
                    {
                        ["deal"] = deal.DealNumber,
                        ["quote"] = $"{deal.DealNumber}-v{quotation.VersionNumber}",
                        ["amount"] = CrmCurrencyFormatter.FormatLakh(quotation.TotalAmount),
                        ["customer"] = (await _customers.GetByIdAsync(tenantId, deal.CustomerId, token))?.Name ?? string.Empty
                    },
                    $"/crm/deals/{deal.Id}", $"deal-won:{deal.Id}:{quotation.Id}", userId, token);
                await _uow.SaveChangesAsync(token);
            }

            await AppendAuditAsync(tenantId, "crm.quotation.accept", "CrmQuotation", quotation.Id, new
            {
                quotation.ContentHash,
                quotation.TotalAmount,
                quotation.VersionNumber,
                dealId = deal.Id,
                evidenceType,
                evidenceReference = reference,
                channel,
                documentId = request.DocumentId
            }, userId, token);
            await AppendAuditAsync(tenantId, "crm.deal.won", "CrmDeal", deal.Id, new
            {
                quotationId = quotation.Id,
                quotation.TotalAmount,
                deal.ExpectedAmount,
                deal.WonAtUtc,
                variance = quotation.TotalAmount - deal.ExpectedAmount
            }, userId, token);
            foreach (var c in cancelled)
                await AppendAuditAsync(tenantId, "crm.quotation.cancel", "CrmQuotation", c.Id, new { reason = CrmConstants.CancelReasons.AcceptedOtherVersion, dealId = deal.Id, previousStatus = c.PreviousStatus, acceptedQuotationId = quotation.Id }, userId, token);

            return await BuildQuotationDtoAsync(tenantId, quotation, deal, token);
        }, ct);
    }
}
