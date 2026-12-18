using System.Text.Json;
using Erp.Application;
using Erp.Domain.Entities;

namespace Erp.Modules.Crm.Application;

public sealed partial class CrmService
{
    private static int ValidateQuantity(decimal? quantity)
    {
        if (!quantity.HasValue || quantity.Value != decimal.Truncate(quantity.Value) || quantity.Value < 1 || quantity.Value > int.MaxValue)
            throw new ErpException(422, ErrorCodes.LineQuantityInvalid, "LINE_QUANTITY_INVALID: quantity must be a whole number of at least 1.", new { field = "quantity" });
        return (int)quantity.Value;
    }

    private static void ApplyQuotationCalculations(CrmQuotation quotation, IReadOnlyList<CrmQuotationLine> lines)
    {
        quotation.TotalAmount = CrmPricingPolicy.QuotationTotal(lines);
        quotation.ContentHash = CrmHash.Compute(lines, quotation.TotalAmount, quotation.Currency, quotation.VersionNumber);
        quotation.SnapshotJson = JsonSerializer.Serialize(new
        {
            quotation.VersionNumber,
            quotation.Currency,
            quotation.TotalAmount,
            quotation.ContentHash,
            lines = lines.OrderBy(l => l.CreatedAtUtc).ThenBy(l => l.Id).Select(l => new { l.ProductId, l.ProductCodeSnapshot, l.ProductNameSnapshot, l.PriceListId, l.PriceListVersion, l.Quantity, l.UnitPriceSnapshot, l.LineTotal })
        }, JsonOpts);
    }

    private static void InvalidateApprovalOnContentChange(CrmQuotation quotation)
    {
        if (quotation.ApprovalStatus != CrmConstants.ApprovalStatuses.NotRequired)
        {
            quotation.ApprovalStatus = CrmConstants.ApprovalStatuses.NotRequired;
            quotation.LastApprovalInvalidated = true;
        }
    }

    private static CrmQuotationLineDto ToDto(CrmQuotationLine l) => new(l.Id, l.QuotationId, l.ProductId, l.ProductCodeSnapshot, l.ProductNameSnapshot, l.PriceListId, l.PriceListVersion, l.Quantity, l.UnitPriceSnapshot, l.LineTotal);
    private static CrmApprovalDto ToDto(CrmQuotationApproval a) => new(a.Id, a.QuotationId, a.ContentHash, a.RequestedByUserId, a.RequestedAtUtc, a.Decision, a.DecidedByUserId, a.DecidedAtUtc, a.Comment);
    private static CrmEvidenceDto ToDto(CrmQuotationEvidence e) => new(e.Id, e.QuotationId, e.Type, e.Reference, e.DocumentId, e.RecordedByUserId, e.RecordedAtUtc);

    private async Task<IReadOnlyList<string>> GetRemovedProductWarningsAsync(Guid tenantId, IReadOnlyList<CrmQuotationLine> lines, CancellationToken ct)
    {
        var warnings = new List<string>();
        foreach (var line in lines)
        {
            var product = await _products.GetByIdAsync(tenantId, line.ProductId, ct);
            var item = product is { IsActive: true }
                ? await _priceLists.FindCurrentItemAsync(tenantId, line.ProductId, line.PriceListId, null, ct)
                : null;
            if (product is null || !product.IsActive || item is null)
                warnings.Add("PRICE_LIST_ITEM_UNAVAILABLE:" + line.ProductCodeSnapshot);
        }
        return warnings;
    }

    private async Task<CrmQuotationDto> BuildQuotationDtoAsync(Guid tenantId, CrmQuotation q, CrmDeal? deal, CancellationToken ct)
    {
        deal ??= await _deals.GetByIdAsync(tenantId, q.DealId, ct);
        var lines = await _quotations.ListLinesAsync(tenantId, q.Id, ct);
        var approvals = await _quotations.ListApprovalsAsync(tenantId, q.Id, ct);
        var evidence = await _quotations.ListEvidenceAsync(tenantId, q.Id, ct);
        var warnings = await GetRemovedProductWarningsAsync(tenantId, lines, ct);
        var customer = deal is not null ? await _customers.GetByIdAsync(tenantId, deal.CustomerId, ct) : null;
        return new CrmQuotationDto(
            q.Id, q.TenantId, q.DealId, deal?.DealNumber, deal?.CustomerId, customer?.Name, deal?.OwnerSalespersonId, q.VersionNumber,
            q.Status, q.ApprovalStatus, q.LastApprovalInvalidated, q.Currency, q.TotalAmount, q.ContentHash, q.SentAtUtc,
            q.ValidUntilUtc, q.AcceptedAtUtc, q.RejectedAtUtc, q.RejectionNote, q.WithdrawnAtUtc, q.WithdrawalReason,
            q.CancelledAtUtc, q.CancelReason, q.ExpiredAtUtc, q.CreatedAtUtc, q.UpdatedAtUtc,
            lines.Select(ToDto).ToList(), approvals.Select(ToDto).ToList(), evidence.Select(ToDto).ToList(), warnings);
    }

    public async Task<CrmQuotationDto> CreateQuotationAsync(Guid tenantId, Guid dealId, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.QuotationsManage, resourceType: "CrmDeal", resourceId: dealId.ToString(), ct: ct);
        var (_, userId) = ActorIds();
        var director = await IsDirectorAsync(tenantId, _context.MembershipId, ct);
        var own = director ? null : await CurrentSalespersonAsync(tenantId, userId, _context.MembershipId, ct);
        return await _uow.ExecuteInTransactionAsync(async token =>
        {
            var deal = await _deals.GetByIdForUpdateAsync(tenantId, dealId, token) ?? throw NotFound();
            if (!director && (own is null || deal.OwnerSalespersonId != own.Id)) throw NotFound();
            if (deal.Stage != CrmConstants.DealStages.Open)
                throw new ErpException(409, ErrorCodes.DealAlreadyClosed, "DEAL_ALREADY_CLOSED: quotations can only be created for Open deals.");
            var version = (await _quotations.MaxVersionAsync(tenantId, dealId, token)) + 1;
            var now = _clock.UtcNow;
            var quotation = new CrmQuotation
            {
                TenantId = tenantId,
                DealId = dealId,
                VersionNumber = version,
                CreatedByUserId = userId,
                UpdatedByUserId = userId,
                Status = CrmConstants.QuotationStatuses.Draft,
                ApprovalStatus = CrmConstants.ApprovalStatuses.NotRequired,
                LastApprovalInvalidated = false,
                Currency = "BDT",
                TotalAmount = 0,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };
            ApplyQuotationCalculations(quotation, Array.Empty<CrmQuotationLine>());
            await _quotations.AddAsync(quotation, token);
            await AppendAuditAsync(tenantId, "crm.quotation.create", "CrmQuotation", quotation.Id, new { dealId, version, quotation.TotalAmount, quotation.Status }, userId, token);
            return await BuildQuotationDtoAsync(tenantId, quotation, deal, token);
        }, ct);
    }

    public async Task<CrmQuotationDto> GetQuotationAsync(Guid tenantId, Guid id, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.QuotationsRead, resourceType: "CrmQuotation", resourceId: id.ToString(), ct: ct);
        var (_, userId) = ActorIds();
        var quotation = await GetAccessibleQuotationAsync(tenantId, userId, _context.MembershipId, id, ct);
        var deal = await _deals.GetByIdAsync(tenantId, quotation.DealId, ct);
        return await BuildQuotationDtoAsync(tenantId, quotation, deal, ct);
    }

    public async Task<PagedResult<CrmQuotationSummaryDto>> ListQuotationsAsync(Guid tenantId, int page, int pageSize, string? status, Guid? dealId, string? search, string? sortBy, string? sortDir, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.QuotationsRead, ct: ct);
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize <= 0 ? 50 : pageSize, 1, 200);
        var (_, userId) = ActorIds();
        Guid? ownerFilter = null;
        if (!await IsDirectorAsync(tenantId, _context.MembershipId, ct))
        {
            var own = await CurrentSalespersonAsync(tenantId, userId, _context.MembershipId, ct);
            if (own is null) return new PagedResult<CrmQuotationSummaryDto>([], page, pageSize, 0);
            ownerFilter = own.Id;
        }
        var paged = await _quotations.ListPagedAsync(tenantId, page, pageSize, status, dealId, search, sortBy, sortDir, ownerFilter, ct);
        var deals = (await _deals.ListAllAsync(tenantId, ct)).ToDictionary(x => x.Id);
        var customers = (await _customers.ListAsync(tenantId, null, true, ct)).ToDictionary(x => x.Id);
        var items = paged.Items.Select(q =>
        {
            deals.TryGetValue(q.DealId, out var d);
            var c = d is not null ? customers.GetValueOrDefault(d.CustomerId) : null;
            return new CrmQuotationSummaryDto(q.Id, q.DealId, d?.DealNumber, c?.Name, d?.OwnerSalespersonId, q.VersionNumber, q.Status, q.ApprovalStatus, q.TotalAmount, q.Currency, q.SentAtUtc, q.ValidUntilUtc, q.AcceptedAtUtc, q.RejectedAtUtc, q.ExpiredAtUtc, q.CreatedAtUtc, q.UpdatedAtUtc, q.ContentHash);
        }).ToList();
        return new PagedResult<CrmQuotationSummaryDto>(items, paged.Page, paged.PageSize, paged.TotalCount);
    }

    public async Task<CrmQuotationDto> AddLineAsync(Guid tenantId, Guid quotationId, CrmLineAddRequest request, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.QuotationsManage, resourceType: "CrmQuotation", resourceId: quotationId.ToString(), ct: ct);
        var quantity = ValidateQuantity(request.Quantity);
        var (_, userId) = ActorIds();
        var director = await IsDirectorAsync(tenantId, _context.MembershipId, ct);
        var own = director ? null : await CurrentSalespersonAsync(tenantId, userId, _context.MembershipId, ct);
        return await _uow.ExecuteInTransactionAsync(async token =>
        {
            var quotation = await _quotations.GetByIdForUpdateAsync(tenantId, quotationId, token) ?? throw NotFound();
            var deal = await _deals.GetByIdAsync(tenantId, quotation.DealId, token) ?? throw NotFound();
            if (!director && (own is null || deal.OwnerSalespersonId != own.Id)) throw NotFound();
            CrmStatePolicy.EnsureDraft(quotation);
            if (deal.Stage != CrmConstants.DealStages.Open) throw new ErpException(409, ErrorCodes.DealAlreadyClosed, "DEAL_ALREADY_CLOSED: deal is not Open.");
            var product = await _products.GetByIdAsync(tenantId, request.ProductId, token);
            var item = product is { IsActive: true } ? await _priceLists.FindCurrentItemAsync(tenantId, request.ProductId, request.PriceListId, request.PriceListVersion, token) : null;
            if (product is null || !product.IsActive || item is null)
                throw new ErpException(422, ErrorCodes.PriceListItemUnavailable, "PRICE_LIST_ITEM_UNAVAILABLE: no active price-list item is available for the product.", new { field = "productId" });
            var now = _clock.UtcNow;
            var line = new CrmQuotationLine
            {
                TenantId = tenantId,
                QuotationId = quotation.Id,
                ProductId = product.Id,
                ProductCodeSnapshot = product.Code,
                ProductNameSnapshot = product.Name,
                PriceListId = item.PriceListId,
                PriceListVersion = item.Version,
                Quantity = quantity,
                UnitPriceSnapshot = item.UnitPrice,
                LineTotal = CrmPricingPolicy.LineTotal(item.UnitPrice, quantity),
                CreatedAtUtc = now
            };
            await _quotations.AddLineAsync(line, token);
            var lines = (await _quotations.ListLinesAsync(tenantId, quotation.Id, token)).ToList();
            lines.Add(line);
            var beforeTotal = quotation.TotalAmount;
            var beforeApprovalStatus = quotation.ApprovalStatus;
            ApplyQuotationCalculations(quotation, lines);
            InvalidateApprovalOnContentChange(quotation);
            quotation.UpdatedAtUtc = now;
            await _quotations.UpdateAsync(quotation, token);
            await _uow.SaveChangesAsync(token);
            await AppendAuditAsync(tenantId, "crm.quotation.line.add", "CrmQuotation", quotation.Id, new
            {
                before = new { totalAmount = beforeTotal, approvalStatus = beforeApprovalStatus },
                after = new { lineId = line.Id, productId = line.ProductId, line.Quantity, line.UnitPriceSnapshot, line.LineTotal, quotation.TotalAmount, quotation.ContentHash, quotation.ApprovalStatus }
            }, userId, token);
            return await BuildQuotationDtoAsync(tenantId, quotation, deal, token);
        }, ct);
    }

    public async Task<CrmQuotationDto> UpdateLineAsync(Guid tenantId, Guid quotationId, Guid lineId, CrmLineUpdateRequest request, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.QuotationsManage, resourceType: "CrmQuotation", resourceId: quotationId.ToString(), ct: ct);
        var quantity = ValidateQuantity(request.Quantity);
        var (_, userId) = ActorIds();
        var director = await IsDirectorAsync(tenantId, _context.MembershipId, ct);
        var own = director ? null : await CurrentSalespersonAsync(tenantId, userId, _context.MembershipId, ct);
        return await _uow.ExecuteInTransactionAsync(async token =>
        {
            var quotation = await _quotations.GetByIdForUpdateAsync(tenantId, quotationId, token) ?? throw NotFound();
            var deal = await _deals.GetByIdAsync(tenantId, quotation.DealId, token) ?? throw NotFound();
            if (!director && (own is null || deal.OwnerSalespersonId != own.Id)) throw NotFound();
            CrmStatePolicy.EnsureDraft(quotation);
            if (deal.Stage != CrmConstants.DealStages.Open) throw new ErpException(409, ErrorCodes.DealAlreadyClosed, "DEAL_ALREADY_CLOSED: deal is not Open.");
            var line = await _quotations.GetLineAsync(tenantId, quotationId, lineId, token) ?? throw NotFound();
            var before = new { line.Quantity, line.LineTotal, quotation.TotalAmount };
            line.Quantity = quantity;
            line.LineTotal = CrmPricingPolicy.LineTotal(line.UnitPriceSnapshot, quantity);
            await _quotations.UpdateLineAsync(line, token);
            var lines = await _quotations.ListLinesAsync(tenantId, quotation.Id, token);
            ApplyQuotationCalculations(quotation, lines);
            InvalidateApprovalOnContentChange(quotation);
            quotation.UpdatedAtUtc = _clock.UtcNow;
            await _quotations.UpdateAsync(quotation, token);
            await _uow.SaveChangesAsync(token);
            await AppendAuditAsync(tenantId, "crm.quotation.line.update", "CrmQuotation", quotation.Id, new { before, after = new { line.Quantity, line.LineTotal, quotation.TotalAmount, quotation.ContentHash } }, userId, token);
            return await BuildQuotationDtoAsync(tenantId, quotation, deal, token);
        }, ct);
    }

    public async Task<CrmQuotationDto> DeleteLineAsync(Guid tenantId, Guid quotationId, Guid lineId, CancellationToken ct = default)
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
            if (deal.Stage != CrmConstants.DealStages.Open) throw new ErpException(409, ErrorCodes.DealAlreadyClosed, "DEAL_ALREADY_CLOSED: deal is not Open.");
            var line = await _quotations.GetLineAsync(tenantId, quotationId, lineId, token) ?? throw NotFound();
            var before = new { line.Quantity, line.LineTotal, quotation.TotalAmount };
            await _quotations.DeleteLineAsync(line, token);
            var lines = (await _quotations.ListLinesAsync(tenantId, quotation.Id, token)).Where(l => l.Id != line.Id).ToList();
            ApplyQuotationCalculations(quotation, lines);
            InvalidateApprovalOnContentChange(quotation);
            quotation.UpdatedAtUtc = _clock.UtcNow;
            await _quotations.UpdateAsync(quotation, token);
            await _uow.SaveChangesAsync(token);
            await AppendAuditAsync(tenantId, "crm.quotation.line.delete", "CrmQuotation", quotation.Id, new { before, after = new { removedLineId = lineId, quotation.TotalAmount, quotation.ContentHash } }, userId, token);
            return await BuildQuotationDtoAsync(tenantId, quotation, deal, token);
        }, ct);
    }

    public async Task<CrmRefreshPricesResult> RefreshPricesAsync(Guid tenantId, Guid quotationId, bool apply, CancellationToken ct = default)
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
            if (deal.Stage != CrmConstants.DealStages.Open) throw new ErpException(409, ErrorCodes.DealAlreadyClosed, "DEAL_ALREADY_CLOSED: deal is not Open.");
            var lines = (await _quotations.ListLinesAsync(tenantId, quotation.Id, token)).ToList();
            var totalBefore = quotation.TotalAmount;
            var differences = new List<CrmRefreshPriceDifference>();
            var unavailable = new List<Guid>();
            foreach (var line in lines)
            {
                var product = await _products.GetByIdAsync(tenantId, line.ProductId, token);
                var item = product is { IsActive: true } ? await _priceLists.FindCurrentItemAsync(tenantId, line.ProductId, line.PriceListId, null, token) : null;
                if (item is null)
                {
                    unavailable.Add(line.ProductId);
                    continue;
                }
                var newLineTotal = CrmPricingPolicy.LineTotal(item.UnitPrice, line.Quantity);
                if (item.UnitPrice != line.UnitPriceSnapshot || item.Version != line.PriceListVersion || newLineTotal != line.LineTotal)
                {
                    differences.Add(new CrmRefreshPriceDifference(line.Id, line.ProductId, line.ProductNameSnapshot, line.UnitPriceSnapshot, item.UnitPrice, line.Quantity, line.Quantity, line.LineTotal, newLineTotal, null));
                    if (apply)
                    {
                        line.UnitPriceSnapshot = item.UnitPrice;
                        line.PriceListVersion = item.Version;
                        line.LineTotal = newLineTotal;
                        await _quotations.UpdateLineAsync(line, token);
                    }
                }
            }
            var totalAfter = apply ? decimal.Round(lines.Sum(l => l.LineTotal), 2, MidpointRounding.AwayFromZero) : decimal.Round(totalBefore + differences.Sum(d => d.NewLineTotal - d.OldLineTotal), 2, MidpointRounding.AwayFromZero);
            if (apply && differences.Count > 0)
            {
                ApplyQuotationCalculations(quotation, lines);
                InvalidateApprovalOnContentChange(quotation);
                quotation.UpdatedAtUtc = _clock.UtcNow;
                await _quotations.UpdateAsync(quotation, token);
                await _uow.SaveChangesAsync(token);
                await AppendAuditAsync(tenantId, "crm.quotation.refresh_prices", "CrmQuotation", quotation.Id, new { before = new { totalAmount = totalBefore }, after = new { quotation.TotalAmount, quotation.ContentHash }, differences = differences.Count, unavailable = unavailable.Count }, userId, token);
            }
            var dto = apply ? await BuildQuotationDtoAsync(tenantId, quotation, deal, token) : null;
            return new CrmRefreshPricesResult(apply, totalBefore, totalAfter, differences, unavailable, dto);
        }, ct);
    }

    public async Task<CrmQuotationDto> DiscardAsync(Guid tenantId, Guid quotationId, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.DealsDiscard, resourceType: "CrmQuotation", resourceId: quotationId.ToString(), ct: ct);
        var (_, userId) = ActorIds();
        var director = await IsDirectorAsync(tenantId, _context.MembershipId, ct);
        var own = director ? null : await CurrentSalespersonAsync(tenantId, userId, _context.MembershipId, ct);
        return await _uow.ExecuteInTransactionAsync(async token =>
        {
            var quotation = await _quotations.GetByIdForUpdateAsync(tenantId, quotationId, token) ?? throw NotFound();
            var deal = await _deals.GetByIdAsync(tenantId, quotation.DealId, token) ?? throw NotFound();
            if (!director && (own is null || deal.OwnerSalespersonId != own.Id)) throw NotFound();
            CrmStatePolicy.EnsureDraft(quotation);
            var now = _clock.UtcNow;
            quotation.Status = CrmConstants.QuotationStatuses.Cancelled;
            quotation.CancelledAtUtc = now; quotation.CancelReason = CrmConstants.CancelReasons.DiscardedDraft; quotation.UpdatedAtUtc = now;
            await _quotations.UpdateAsync(quotation, token);
            await _uow.SaveChangesAsync(token);
            await AppendAuditAsync(tenantId, "crm.quotation.discard", "CrmQuotation", quotation.Id, new { before = new { status = CrmConstants.QuotationStatuses.Draft }, after = new { quotation.Status, quotation.CancelReason } }, userId, token);
            return await BuildQuotationDtoAsync(tenantId, quotation, deal, token);
        }, ct);
    }

    public async Task<CrmQuotationDto> CreateVersionAsync(Guid tenantId, Guid quotationId, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.QuotationsManage, resourceType: "CrmQuotation", resourceId: quotationId.ToString(), ct: ct);
        var (_, userId) = ActorIds();
        var director = await IsDirectorAsync(tenantId, _context.MembershipId, ct);
        var own = director ? null : await CurrentSalespersonAsync(tenantId, userId, _context.MembershipId, ct);
        return await _uow.ExecuteInTransactionAsync(async token =>
        {
            var source = await _quotations.GetByIdAsync(tenantId, quotationId, token) ?? throw NotFound();
            var deal = await _deals.GetByIdForUpdateAsync(tenantId, source.DealId, token) ?? throw NotFound();
            if (!director && (own is null || deal.OwnerSalespersonId != own.Id)) throw NotFound();
            if (deal.Stage != CrmConstants.DealStages.Open) throw new ErpException(409, ErrorCodes.DealAlreadyClosed, "DEAL_ALREADY_CLOSED: a new version requires an Open deal.");
            var sourceLines = await _quotations.ListLinesAsync(tenantId, source.Id, token);
            var version = (await _quotations.MaxVersionAsync(tenantId, deal.Id, token)) + 1;
            var now = _clock.UtcNow;
            var created = new CrmQuotation
            {
                TenantId = tenantId,
                DealId = deal.Id,
                VersionNumber = version,
                CreatedByUserId = userId,
                UpdatedByUserId = userId,
                Status = CrmConstants.QuotationStatuses.Draft,
                ApprovalStatus = CrmConstants.ApprovalStatuses.NotRequired,
                LastApprovalInvalidated = false,
                Currency = "BDT",
                TotalAmount = 0,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };
            var newLines = sourceLines.Select(l => new CrmQuotationLine
            {
                TenantId = tenantId,
                QuotationId = created.Id,
                ProductId = l.ProductId,
                ProductCodeSnapshot = l.ProductCodeSnapshot,
                ProductNameSnapshot = l.ProductNameSnapshot,
                PriceListId = l.PriceListId,
                PriceListVersion = l.PriceListVersion,
                Quantity = l.Quantity,
                UnitPriceSnapshot = l.UnitPriceSnapshot,
                LineTotal = l.LineTotal,
                CreatedAtUtc = now
            }).ToList();
            ApplyQuotationCalculations(created, newLines);
            await _quotations.AddAsync(created, token);
            foreach (var line in newLines) await _quotations.AddLineAsync(line, token);
            await _uow.SaveChangesAsync(token);
            await AppendAuditAsync(tenantId, "crm.quotation.version.create", "CrmQuotation", created.Id, new { sourceQuotationId = source.Id, dealId = deal.Id, created.VersionNumber, created.TotalAmount, created.ContentHash }, userId, token);
            return await BuildQuotationDtoAsync(tenantId, created, deal, token);
        }, ct);
    }
}
