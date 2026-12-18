using System.Net;
using System.Text.Json;
using Erp.Application;
using Erp.Domain.Entities;
using Erp.Infrastructure.Persistence;
using Erp.Modules.Crm.Application;
using Erp.Modules.Crm.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Erp.ApiTests;

[Collection("api")]
public class CrmAcceptanceExpiryApiTests
{
    private readonly ApiTestFixture _fx;
    public CrmAcceptanceExpiryApiTests(ApiTestFixture fx) { _fx = fx; }

    private async Task<string> CreateSalespersonAsync(string adminToken, string token, string displayName)
    {
        var claims = CrmApiTestKit.Claims(token);
        var sp = await _fx.OkJsonAsync(HttpMethod.Post, "/api/app/crm/admin/salespeople", new { code = "SP-" + Guid.NewGuid().ToString("N")[..6], displayName, userId = claims.UserId, membershipId = claims.MembershipId, isActive = true }, adminToken);
        return sp.GetProperty("id").GetString()!;
    }

    private async Task<(string CustomerId, string ProductId, string PriceListId)> SetupReferenceAsync(string adminToken)
    {
        var refs = await _fx.CreateReferenceAsync(adminToken);
        return (refs.GetProperty("customer").GetProperty("id").GetString()!, refs.GetProperty("product").GetProperty("id").GetString()!, refs.GetProperty("priceList").GetProperty("id").GetString()!);
    }

    private async Task<string> CreateSentVersionAsync(string token, string customerId, string productId, string dealTitle)
    {
        var deal = await _fx.OkJsonAsync(HttpMethod.Post, "/api/app/crm/deals", new { customerId, expectedAmount = 60000m, title = dealTitle }, token);
        var q = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/deals/{deal.GetProperty("id").GetString()}/quotations", new { }, token);
        var qid = q.GetProperty("id").GetString()!;
        await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{qid}/lines", new { productId, quantity = 1 }, token);
        await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{qid}/send", new { }, token);
        return qid;
    }

    [Fact]
    public async Task Acceptance_WhenValid_IsAtomicIdempotentAndCancelsOtherVersions()
    {
        var (adminToken, _, _) = await _fx.CreateCrmUserAsync("crmadmin", "CrmAdmin");
        var (rahimToken, _, _) = await _fx.CreateCrmUserAsync("rahim", "CrmSalesperson");
        var (karimToken, _, _) = await _fx.CreateCrmUserAsync("karim", "CrmSalesperson");
        await CreateSalespersonAsync(adminToken, rahimToken, "Rahim");
        await CreateSalespersonAsync(adminToken, karimToken, "Karim");
        var (customerId, productId, _) = await SetupReferenceAsync(adminToken);

        var deal = await _fx.OkJsonAsync(HttpMethod.Post, "/api/app/crm/deals", new { customerId, expectedAmount = 60000m, title = "Atomic acceptance" }, rahimToken);
        var dealId = deal.GetProperty("id").GetString()!;
        var q1 = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/deals/{dealId}/quotations", new { }, rahimToken);
        var v1 = q1.GetProperty("id").GetString()!;
        await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{v1}/lines", new { productId, quantity = 1 }, rahimToken);
        await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{v1}/send", new { }, rahimToken);
        var v2Draft = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{v1}/create-version", new { }, rahimToken);
        var v2 = v2Draft.GetProperty("id").GetString()!;
        Assert.Equal(2, v2Draft.GetProperty("versionNumber").GetInt32());
        await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{v2}/send", new { }, rahimToken);

        // Karim cannot see/react to Rahim's quotation or download PDF.
        var otherGet = await _fx.ErrorJsonAsync(HttpMethod.Get, $"/api/app/crm/quotations/{v2}", null, karimToken);
        Assert.Equal(HttpStatusCode.NotFound, (HttpStatusCode)otherGet.Status);
        var otherPdf = await _fx.ErrorJsonAsync(HttpMethod.Get, $"/api/app/crm/quotations/{v2}/pdf", null, karimToken);
        Assert.Equal(HttpStatusCode.NotFound, (HttpStatusCode)otherPdf.Status);
        var dashboardDenied = await _fx.ErrorJsonAsync(HttpMethod.Get, "/api/app/crm/dashboard/director", null, rahimToken);
        Assert.Equal(403, dashboardDenied.Status);

        var noEvidence = await _fx.ErrorJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{v2}/accept", new { }, rahimToken);
        Assert.Equal(422, noEvidence.Status);
        Assert.Equal("EVIDENCE_REQUIRED", noEvidence.Body.GetProperty("code").GetString());

        var acceptKey = "accept-" + Guid.NewGuid().ToString("N");
        var acceptBody = new { evidenceType = "SignedCopy", evidenceReference = "SIGNED-REF-001", channel = "SignedCopy" };
        var accepted = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{v2}/accept", acceptBody, rahimToken, acceptKey);
        Assert.Equal("Accepted", accepted.GetProperty("status").GetString());
        var acceptedAt = accepted.GetProperty("acceptedAtUtc").GetDateTime();

        var wonDeal = await _fx.OkJsonAsync(HttpMethod.Get, $"/api/app/crm/deals/{dealId}", null, rahimToken);
        Assert.Equal("Won", wonDeal.GetProperty("stage").GetString());
        Assert.Equal(v2, wonDeal.GetProperty("wonQuotationId").GetString());
        Assert.Equal(60000m, wonDeal.GetProperty("wonQuotationTotalAmount").GetDecimal());
        Assert.Equal(0m, wonDeal.GetProperty("variance").GetDecimal());

        var versions = await _fx.OkJsonAsync(HttpMethod.Get, $"/api/app/crm/deals/{dealId}/quotations", null, rahimToken);
        var v1State = versions.EnumerateArray().Single(v => v.GetProperty("id").GetString() == v1);
        Assert.Equal("Cancelled", v1State.GetProperty("status").GetString());
        Assert.Equal("AcceptedOtherVersion", v1State.GetProperty("cancelReason").GetString());

        // Idempotent replay returns original success and does not win twice or add audit rows.
        var replay = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{v2}/accept", acceptBody, rahimToken, acceptKey);
        Assert.Equal(acceptedAt, replay.GetProperty("acceptedAtUtc").GetDateTime());
        var reusedKeyOtherQuote = await _fx.ErrorJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{v1}/accept", acceptBody, rahimToken, acceptKey);
        Assert.Equal(409, reusedKeyOtherQuote.Status);
        Assert.Equal("IDEMPOTENCY_KEY_REUSED", reusedKeyOtherQuote.Body.GetProperty("code").GetString());

        var dealAudit = await _fx.OkJsonAsync(HttpMethod.Get, $"/api/app/crm/deals/{dealId}/audit", null, rahimToken);
        var acceptanceRows = dealAudit.EnumerateArray().Where(a => a.GetProperty("action").GetString() is "crm.quotation.accept" or "crm.deal.won" or "crm.quotation.cancel").ToList();
        Assert.Contains(acceptanceRows, a => a.GetProperty("action").GetString() == "crm.quotation.accept");
        Assert.Contains(acceptanceRows, a => a.GetProperty("action").GetString() == "crm.deal.won");
        Assert.Contains(acceptanceRows, a => a.GetProperty("action").GetString() == "crm.quotation.cancel");
        Assert.Equal(1, acceptanceRows.Count(a => a.GetProperty("action").GetString() == "crm.quotation.accept"));
        Assert.Equal(1, acceptanceRows.Count(a => a.GetProperty("action").GetString() == "crm.deal.won"));
        var correlationIds = acceptanceRows.Select(a => a.GetProperty("correlationId").GetString()).Distinct().ToList();
        Assert.Single(correlationIds);

        // Concurrent acceptance of two Sent versions: exactly one wins, other gets DEAL_ALREADY_CLOSED.
        var concurrentDeal = await _fx.OkJsonAsync(HttpMethod.Post, "/api/app/crm/deals", new { customerId, expectedAmount = 60000m, title = "Concurrent acceptance" }, rahimToken);
        var concurrentDealId = concurrentDeal.GetProperty("id").GetString()!;
        var c1 = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/deals/{concurrentDealId}/quotations", new { }, rahimToken);
        var c1id = c1.GetProperty("id").GetString()!;
        await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{c1id}/lines", new { productId, quantity = 1 }, rahimToken);
        await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{c1id}/send", new { }, rahimToken);
        var c2draft = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{c1id}/create-version", new { }, rahimToken);
        var c2id = c2draft.GetProperty("id").GetString()!;
        await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{c2id}/send", new { }, rahimToken);
        var tasks = new[]
        {
            _fx.JsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{c1id}/accept", new { evidenceType = "Email", evidenceReference = "EM-1", channel = "Email" }, rahimToken, "concurrent-a-" + Guid.NewGuid().ToString("N")),
            _fx.JsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{c2id}/accept", new { evidenceType = "Email", evidenceReference = "EM-2", channel = "Email" }, rahimToken, "concurrent-b-" + Guid.NewGuid().ToString("N"))
        };
        var responses = await Task.WhenAll(tasks);
        var statuses = responses.Select(r => (int)r.StatusCode).OrderBy(x => x).ToList();
        Assert.Equal(new[] { 200, 409 }, statuses);
        var loserText = await responses.Single(r => (int)r.StatusCode == 409).Content.ReadAsStringAsync();
        Assert.Contains("DEAL_ALREADY_CLOSED", loserText);
        var concurrentWon = await _fx.OkJsonAsync(HttpMethod.Get, $"/api/app/crm/deals/{concurrentDealId}", null, rahimToken);
        Assert.Equal("Won", concurrentWon.GetProperty("stage").GetString());
        var concurrentVersions = await _fx.OkJsonAsync(HttpMethod.Get, $"/api/app/crm/deals/{concurrentDealId}/quotations", null, rahimToken);
        Assert.Single(concurrentVersions.EnumerateArray(), v => v.GetProperty("status").GetString() == "Accepted");
    }

    [Fact]
    public async Task QuotationValidity_WhenExpiredOrExpiringSoon_EnforcesSynchronousExpiryJobAndOwnership()
    {
        var (adminToken, _, _) = await _fx.CreateCrmUserAsync("crmadmin", "CrmAdmin");
        var (rahimToken, _, _) = await _fx.CreateCrmUserAsync("rahim", "CrmSalesperson");
        var (karimToken, _, _) = await _fx.CreateCrmUserAsync("karim", "CrmSalesperson");
        await CreateSalespersonAsync(adminToken, rahimToken, "Rahim");
        await CreateSalespersonAsync(adminToken, karimToken, "Karim");
        var (customerId, productId, _) = await SetupReferenceAsync(adminToken);
        var demoTenantId = Guid.Parse(CrmApiTestKit.Claims(rahimToken).TenantId ?? (await _fx.GetJsonAsync("/api/app/tenants/current/usage", rahimToken)).GetProperty("tenantId").GetString()!);

        var expiredQid = await CreateSentVersionAsync(rahimToken, customerId, productId, "Expiry sync");
        using (var scope = _fx.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
            var quote = await db.CrmQuotations.IgnoreQueryFilters().FirstAsync(q => q.Id == Guid.Parse(expiredQid));
            quote.SentAtUtc = DateTime.UtcNow.AddDays(-16);
            quote.ValidUntilUtc = DateTime.UtcNow.AddMinutes(-1);
            await db.SaveChangesAsync();
        }
        var acceptExpired = await _fx.ErrorJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{expiredQid}/accept", new { evidenceType = "Email", evidenceReference = "EM-EXP", channel = "Email" }, rahimToken);
        Assert.Equal(409, acceptExpired.Status);
        Assert.Equal("QUOTATION_EXPIRED", acceptExpired.Body.GetProperty("code").GetString());
        var dealAfterRefusal = await _fx.OkJsonAsync(HttpMethod.Get, $"/api/app/crm/deals/{(await _fx.OkJsonAsync(HttpMethod.Get, $"/api/app/crm/quotations/{expiredQid}", null, rahimToken)).GetProperty("dealId").GetString()}", null, rahimToken);
        Assert.Equal("Open", dealAfterRefusal.GetProperty("stage").GetString());

        var job = _fx.Services.GetRequiredService<CrmExpiryJob>();
        var first = await job.RunTenantAsync(demoTenantId);
        Assert.True(first.Expired >= 1);
        var expiredQuote = await _fx.OkJsonAsync(HttpMethod.Get, $"/api/app/crm/quotations/{expiredQid}", null, rahimToken);
        Assert.Equal("Expired", expiredQuote.GetProperty("status").GetString());
        await job.RunTenantAsync(demoTenantId);
        var audit = await _fx.OkJsonAsync(HttpMethod.Get, $"/api/app/crm/quotations/{expiredQid}/audit", null, rahimToken);
        Assert.Equal(1, audit.EnumerateArray().Count(a => a.GetProperty("action").GetString() == "crm.quotation.expire" && a.GetProperty("resourceId").GetString() == expiredQid));

        // Expiring soon with 2 days left is included in days=3 but not days=1, and only visible to owner/director.
        var soonQid = await CreateSentVersionAsync(rahimToken, customerId, productId, "Expiring soon");
        using (var scope = _fx.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
            var quote = await db.CrmQuotations.IgnoreQueryFilters().FirstAsync(q => q.Id == Guid.Parse(soonQid));
            quote.ValidUntilUtc = DateTime.UtcNow.AddDays(2);
            await db.SaveChangesAsync();
        }
        var soon3 = await _fx.OkJsonAsync(HttpMethod.Get, "/api/app/crm/quotations/expiring?days=3", null, rahimToken);
        Assert.Contains(soon3.EnumerateArray(), q => q.GetProperty("id").GetString() == soonQid);
        var soon1 = await _fx.OkJsonAsync(HttpMethod.Get, "/api/app/crm/quotations/expiring?days=1", null, rahimToken);
        Assert.DoesNotContain(soon1.EnumerateArray(), q => q.GetProperty("id").GetString() == soonQid);
        var karimSoon = await _fx.OkJsonAsync(HttpMethod.Get, "/api/app/crm/quotations/expiring?days=3", null, karimToken);
        Assert.DoesNotContain(karimSoon.EnumerateArray(), q => q.GetProperty("id").GetString() == soonQid);

        // Expiry-soon notice is queued once with dedupe log and idempotent rerun.
        var sweep = await job.RunTenantAsync(demoTenantId);
        Assert.True(sweep.NoticesQueued >= 1);
        long noticeCount;
        long queueCount;
        long notificationCount;
        using (var scope = _fx.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
            var tid = Guid.Parse(CrmApiTestKit.Claims(rahimToken).TenantId!);
            var soonId = Guid.Parse(soonQid);
            noticeCount = await db.CrmNoticeLogs.IgnoreQueryFilters().CountAsync(n => n.TenantId == tid && n.QuotationId == soonId && n.NoticeType == "ExpirySoon");
            queueCount = await db.EmailQueueMessages.IgnoreQueryFilters().CountAsync(e => e.TenantId == tid && e.TemplateKey == "CrmExpirySoon" && e.IdempotencyKey == "expiry-soon:" + soonQid);
            notificationCount = await db.NotificationMessages.IgnoreQueryFilters().CountAsync(n => n.TenantId == tid && n.TemplateKey == "CrmExpirySoon");
            Assert.Equal(1, noticeCount);
            Assert.Equal(1, queueCount);
            Assert.True(notificationCount >= 1);
        }
        await job.RunTenantAsync(demoTenantId);
        using (var scope = _fx.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
            var tid = Guid.Parse(CrmApiTestKit.Claims(rahimToken).TenantId!);
            var soonId = Guid.Parse(soonQid);
            Assert.Equal(1, await db.CrmNoticeLogs.IgnoreQueryFilters().CountAsync(n => n.TenantId == tid && n.QuotationId == soonId && n.NoticeType == "ExpirySoon"));
            Assert.Equal(1, await db.EmailQueueMessages.IgnoreQueryFilters().CountAsync(e => e.TenantId == tid && e.TemplateKey == "CrmExpirySoon" && e.IdempotencyKey == "expiry-soon:" + soonQid));
            Assert.Equal(notificationCount, await db.NotificationMessages.IgnoreQueryFilters().CountAsync(n => n.TenantId == tid && n.TemplateKey == "CrmExpirySoon"));
        }


        // Reject/withdraw require notes/reasons; discarded draft becomes Cancelled/DiscardedDraft.
        var deal = await _fx.OkJsonAsync(HttpMethod.Post, "/api/app/crm/deals", new { customerId, expectedAmount = 60000m }, rahimToken);
        var draft = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/deals/{deal.GetProperty("id").GetString()}/quotations", new { }, rahimToken);
        var draftId = draft.GetProperty("id").GetString()!;
        await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{draftId}/lines", new { productId, quantity = 1 }, rahimToken);
        await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{draftId}/send", new { }, rahimToken);
        var rejectNoNote = await _fx.ErrorJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{draftId}/reject", new { }, rahimToken);
        Assert.Equal(422, rejectNoNote.Status);
        var rejected = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{draftId}/reject", new { note = "Customer declined" }, rahimToken);
        Assert.Equal("Rejected", rejected.GetProperty("status").GetString());
        var acceptRejected = await _fx.ErrorJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{draftId}/accept", new { evidenceType = "Email", evidenceReference = "E", channel = "Email" }, rahimToken);
        Assert.Equal("QUOTATION_NOT_ACCEPTABLE", acceptRejected.Body.GetProperty("code").GetString());

        var draft2 = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/deals/{deal.GetProperty("id").GetString()}/quotations", new { }, rahimToken);
        var draft2Id = draft2.GetProperty("id").GetString()!;
        await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{draft2Id}/lines", new { productId, quantity = 1 }, rahimToken);
        await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{draft2Id}/send", new { }, rahimToken);
        var withdrawNoReason = await _fx.ErrorJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{draft2Id}/withdraw", new { }, rahimToken);
        Assert.Equal(422, withdrawNoReason.Status);
        var withdrawn = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{draft2Id}/withdraw", new { reason = "Customer requested changes" }, rahimToken);
        Assert.Equal("Withdrawn", withdrawn.GetProperty("status").GetString());
        var acceptWithdrawn = await _fx.ErrorJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{draft2Id}/accept", new { evidenceType = "Email", evidenceReference = "E", channel = "Email" }, rahimToken);
        Assert.Equal("QUOTATION_NOT_ACCEPTABLE", acceptWithdrawn.Body.GetProperty("code").GetString());

        var draft3 = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/deals/{deal.GetProperty("id").GetString()}/quotations", new { }, rahimToken);
        var draft3Id = draft3.GetProperty("id").GetString()!;
        var discarded = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{draft3Id}/discard", new { }, rahimToken);
        Assert.Equal("Cancelled", discarded.GetProperty("status").GetString());
        Assert.Equal("DiscardedDraft", discarded.GetProperty("cancelReason").GetString());
        var discardSent = await _fx.ErrorJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{draftId}/discard", new { }, rahimToken);
        Assert.Equal(409, discardSent.Status);
        Assert.Equal("QUOTATION_NOT_EDITABLE", discardSent.Body.GetProperty("code").GetString());

        // Empty draft cannot be sent.
        var emptyDraft = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/deals/{deal.GetProperty("id").GetString()}/quotations", new { }, rahimToken);
        var emptySend = await _fx.ErrorJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{emptyDraft.GetProperty("id").GetString()}/send", new { }, rahimToken);
        Assert.Equal(422, emptySend.Status);
        Assert.Equal("QUOTATION_NO_LINES", emptySend.Body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Acceptance_WhenFailureInjectedAfterQuotationUpdate_RollsBackAllChanges()
    {
        var (adminToken, _, _) = await _fx.CreateCrmUserAsync("crmadmin", "CrmAdmin");
        var (rahimToken, _, _) = await _fx.CreateCrmUserAsync("rahim", "CrmSalesperson");
        await CreateSalespersonAsync(adminToken, rahimToken, "Rahim");
        var (customerId, productId, _) = await SetupReferenceAsync(adminToken);
        var deal = await _fx.OkJsonAsync(HttpMethod.Post, "/api/app/crm/deals", new { customerId, expectedAmount = 60000m, title = "Rollback injection" }, rahimToken);
        var dealId = deal.GetProperty("id").GetString()!;
        var q1 = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/deals/{dealId}/quotations", new { }, rahimToken);
        var v1 = q1.GetProperty("id").GetString()!;
        await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{v1}/lines", new { productId, quantity = 1 }, rahimToken);
        await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{v1}/send", new { }, rahimToken);
        var v2Draft = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{v1}/create-version", new { }, rahimToken);
        var v2 = v2Draft.GetProperty("id").GetString()!;
        await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{v2}/send", new { }, rahimToken);

        var claims = CrmApiTestKit.Claims(rahimToken);
        var tenantId = Guid.Parse(claims.TenantId!);
        using (var scope = _fx.Services.CreateScope())
        {
            var tc = scope.ServiceProvider.GetRequiredService<ITenantContext>();
            tc.IsGlobalAccess = false;
            tc.IsPlatformAdmin = false;
            tc.TenantId = tenantId;
            tc.UserId = Guid.Parse(claims.UserId);
            tc.MembershipId = Guid.Parse(claims.MembershipId!);
            tc.CorrelationId = "rollback-injection";
            var svc = scope.ServiceProvider.GetRequiredService<CrmService>();
            svc.AcceptanceAfterQuotationUpdateHook = _ => throw new InvalidOperationException("injected failure");
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => svc.AcceptAsync(tenantId, Guid.Parse(v2), new CrmAcceptRequest("SignedCopy", "E-ROLLBACK", null, "SignedCopy"), null));
            Assert.Equal("injected failure", ex.Message);
        }

        using (var scope = _fx.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
            var tid = Guid.Parse(claims.TenantId!);
            var dealRow = await db.CrmDeals.IgnoreQueryFilters().FirstAsync(d => d.Id == Guid.Parse(dealId));
            Assert.Equal(CrmConstants.DealStages.Open, dealRow.Stage);
            Assert.Null(dealRow.WonQuotationId);
            Assert.Equal(CrmConstants.QuotationStatuses.Sent, (await db.CrmQuotations.IgnoreQueryFilters().FirstAsync(q => q.Id == Guid.Parse(v2))).Status);
            Assert.Equal(CrmConstants.QuotationStatuses.Sent, (await db.CrmQuotations.IgnoreQueryFilters().FirstAsync(q => q.Id == Guid.Parse(v1))).Status);
            Assert.Equal(0, await db.CrmQuotationEvidence.IgnoreQueryFilters().CountAsync(e => e.TenantId == tid && e.QuotationId == Guid.Parse(v2)));
            Assert.Equal(0, await db.AuditEvents.IgnoreQueryFilters().CountAsync(a => a.TenantId == tid && a.Action == "crm.quotation.accept" && a.ResourceId == v2));
            Assert.Equal(0, await db.AuditEvents.IgnoreQueryFilters().CountAsync(a => a.TenantId == tid && a.Action == "crm.deal.won" && a.ResourceId == dealId));
        }
    }

    [Fact]
    public async Task Acceptance_WhenRacingLost_OnlyOneOperationCommitsAndLoserGetsDealAlreadyClosed()
    {
        var (adminToken, _, _) = await _fx.CreateCrmUserAsync("crmadmin", "CrmAdmin");
        var (rahimToken, _, _) = await _fx.CreateCrmUserAsync("rahim", "CrmSalesperson");
        await CreateSalespersonAsync(adminToken, rahimToken, "Rahim");
        var (customerId, productId, _) = await SetupReferenceAsync(adminToken);
        var deal = await _fx.OkJsonAsync(HttpMethod.Post, "/api/app/crm/deals", new { customerId, expectedAmount = 60000m, title = "Lost accept race" }, rahimToken);
        var dealId = deal.GetProperty("id").GetString()!;
        var quote = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/deals/{dealId}/quotations", new { }, rahimToken);
        var qid = quote.GetProperty("id").GetString()!;
        await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{qid}/lines", new { productId, quantity = 1 }, rahimToken);
        await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{qid}/send", new { }, rahimToken);

        var acceptTask = _fx.JsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{qid}/accept", new { evidenceType = "SignedCopy", evidenceReference = "RACE-EVIDENCE", channel = "SignedCopy" }, rahimToken, "race-accept-" + Guid.NewGuid().ToString("N"));
        var lostTask = _fx.JsonAsync(HttpMethod.Post, $"/api/app/crm/deals/{dealId}/mark-lost", new { reasonCode = "PriceTooHigh" }, rahimToken);
        var responses = await Task.WhenAll(acceptTask, lostTask);
        Assert.Equal(new[] { 200, 409 }, responses.Select(r => (int)r.StatusCode).OrderBy(x => x).ToArray());
        var loser = responses.Single(r => (int)r.StatusCode == 409);
        var loserText = await loser.Content.ReadAsStringAsync();
        Assert.Contains("DEAL_ALREADY_CLOSED", loserText);

        var finalDeal = await _fx.OkJsonAsync(HttpMethod.Get, $"/api/app/crm/deals/{dealId}", null, rahimToken);
        var finalQuote = await _fx.OkJsonAsync(HttpMethod.Get, $"/api/app/crm/quotations/{qid}", null, rahimToken);
        if (finalDeal.GetProperty("stage").GetString() == "Won")
        {
            Assert.Equal("Accepted", finalQuote.GetProperty("status").GetString());
            Assert.Equal(qid, finalDeal.GetProperty("wonQuotationId").GetString());
        }
        else
        {
            Assert.Equal("Lost", finalDeal.GetProperty("stage").GetString());
            Assert.Equal("Withdrawn", finalQuote.GetProperty("status").GetString());
            Assert.Equal("DealLost", finalQuote.GetProperty("withdrawalReason").GetString());
        }
    }

    [Fact]
    public async Task Acceptance_WhenEvidenceDocumentBelongsToAnotherTenant_ReturnsNotFoundAndDoesNotAccept()
    {
        var (adminToken, _, _) = await _fx.CreateCrmUserAsync("crmadmin", "CrmAdmin");
        var (rahimToken, _, _) = await _fx.CreateCrmUserAsync("rahim", "CrmSalesperson");
        await CreateSalespersonAsync(adminToken, rahimToken, "Rahim");
        var (customerId, productId, _) = await SetupReferenceAsync(adminToken);
        var qid = await CreateSentVersionAsync(rahimToken, customerId, productId, "Cross tenant evidence");
        Guid otherDocumentId;
        using (var scope = _fx.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
            var otherTenant = await db.Tenants.IgnoreQueryFilters().FirstAsync(t => t.Code == "DEMO2");
            var document = new DocumentMetadata
            {
                TenantId = otherTenant.Id,
                FileName = "other-tenant-secret.pdf",
                ContentType = "application/pdf",
                SizeBytes = 128,
                Sha256 = new string('a', 64),
                Category = "CRM",
                Version = 1,
                StorageKey = "other/tenant/secret.pdf",
                CreatedAtUtc = DateTime.UtcNow
            };
            db.DocumentMetadata.Add(document);
            await db.SaveChangesAsync();
            otherDocumentId = document.Id;
        }

        var denied = await _fx.ErrorJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{qid}/accept",
            new { evidenceType = "SignedCopy", evidenceReference = "FallbackRef", documentId = otherDocumentId, channel = "SignedCopy" }, rahimToken);
        Assert.Equal(404, denied.Status);
        var quote = await _fx.OkJsonAsync(HttpMethod.Get, $"/api/app/crm/quotations/{qid}", null, rahimToken);
        Assert.Equal("Sent", quote.GetProperty("status").GetString());
        using (var scope = _fx.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
            var tenantId = Guid.Parse(CrmApiTestKit.Claims(rahimToken).TenantId!);
            Assert.Equal(0, await db.CrmQuotationEvidence.IgnoreQueryFilters().CountAsync(e => e.TenantId == tenantId && e.QuotationId == Guid.Parse(qid)));
        }
    }

    [Fact]
    public async Task Acceptance_WhenConcurrentRetryUsesSameIdempotencyKey_ReplaysSingleAtomicCommit()
    {
        var (adminToken, _, _) = await _fx.CreateCrmUserAsync("crmadmin", "CrmAdmin");
        var (rahimToken, _, _) = await _fx.CreateCrmUserAsync("rahim", "CrmSalesperson");
        await CreateSalespersonAsync(adminToken, rahimToken, "Rahim");
        var (customerId, productId, _) = await SetupReferenceAsync(adminToken);
        var qid = await CreateSentVersionAsync(rahimToken, customerId, productId, "Same key concurrency");
        var body = new { evidenceType = "SignedCopy", evidenceReference = "SAME-KEY-EVIDENCE", channel = "SignedCopy" };
        var key = "same-key-" + Guid.NewGuid().ToString("N")[..12];
        var responses = await Task.WhenAll(
            _fx.JsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{qid}/accept", body, rahimToken, key),
            _fx.JsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{qid}/accept", body, rahimToken, key));
        Assert.All(responses, r => Assert.Equal(200, (int)r.StatusCode));
        var payloads = responses.Select(r => r.Content.ReadAsStringAsync().GetAwaiter().GetResult()).ToList();
        Assert.Equal(payloads[0], payloads[1]);
        using (var scope = _fx.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
            var tenantId = Guid.Parse(CrmApiTestKit.Claims(rahimToken).TenantId!);
            Assert.Equal(1, await db.CrmQuotationEvidence.IgnoreQueryFilters().CountAsync(e => e.TenantId == tenantId && e.QuotationId == Guid.Parse(qid)));
            Assert.Equal(1, await db.AuditEvents.IgnoreQueryFilters().CountAsync(a => a.TenantId == tenantId && a.Action == "crm.quotation.accept" && a.ResourceId == qid));
            var dealId = await db.CrmQuotations.IgnoreQueryFilters().Where(q => q.Id == Guid.Parse(qid)).Select(q => q.DealId).FirstAsync();
            Assert.Equal(1, await db.AuditEvents.IgnoreQueryFilters().CountAsync(a => a.TenantId == tenantId && a.Action == "crm.deal.won" && a.ResourceId == dealId.ToString()));
        }
    }

    [Fact]
    public async Task RefreshPrices_WhenNoDifferencesOnApprovedDraft_KeepsApprovalValidWithoutAudit()
    {
        var (adminToken, _, _) = await _fx.CreateCrmUserAsync("crmadmin", "CrmAdmin");
        var (rahimToken, _, _) = await _fx.CreateCrmUserAsync("rahim", "CrmSalesperson");
        var (directorToken, _, _) = await _fx.CreateCrmUserAsync("director", "CrmSalesDirector");
        await CreateSalespersonAsync(adminToken, rahimToken, "Rahim");
        var refs = await _fx.CreateReferenceAsync(adminToken, price: 60000m);
        var customerId = refs.GetProperty("customer").GetProperty("id").GetString()!;
        var productId = refs.GetProperty("product").GetProperty("id").GetString()!;
        var deal = await _fx.OkJsonAsync(HttpMethod.Post, "/api/app/crm/deals", new { customerId, expectedAmount = 120000m, title = "No diff refresh" }, rahimToken);
        var dealId = deal.GetProperty("id").GetString()!;
        var quote = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/deals/{dealId}/quotations", new { }, rahimToken);
        var qid = quote.GetProperty("id").GetString()!;
        await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{qid}/lines", new { productId, quantity = 2 }, rahimToken);
        var submitted = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{qid}/submit-for-approval", new { comment = "Needs approval" }, rahimToken);
        var hash = submitted.GetProperty("contentHash").GetString()!;
        var approved = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{qid}/approve", new { expectedContentHash = hash, comment = "Approved" }, directorToken);
        Assert.Equal("Approved", approved.GetProperty("approvalStatus").GetString());

        var refresh = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{qid}/refresh-prices?apply=true", new { }, rahimToken);
        Assert.Equal(0, refresh.GetProperty("differences").GetArrayLength());
        var after = await _fx.OkJsonAsync(HttpMethod.Get, $"/api/app/crm/quotations/{qid}", null, rahimToken);
        Assert.Equal("Approved", after.GetProperty("approvalStatus").GetString());
        Assert.False(after.GetProperty("lastApprovalInvalidated").GetBoolean());
        using (var scope = _fx.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
            var tenantId = Guid.Parse(CrmApiTestKit.Claims(rahimToken).TenantId!);
            Assert.Equal(0, await db.AuditEvents.IgnoreQueryFilters().CountAsync(a => a.TenantId == tenantId && a.Action == "crm.quotation.refresh_prices" && a.ResourceId == qid));
        }
    }
}
