using System.Net;
using System.Text.Json;
using Xunit;

namespace Erp.ApiTests;

[Collection("api")]
public class CrmQuotationLifecycleApiTests
{
    private readonly ApiTestFixture _fx;
    public CrmQuotationLifecycleApiTests(ApiTestFixture fx) { _fx = fx; }

    private async Task<(string Id, string ItemId)> CreateProductWithPriceAsync(string adminToken, string priceListId, string name, decimal price, int version = 1)
    {
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var product = await _fx.OkJsonAsync(HttpMethod.Post, "/api/app/crm/admin/products", new { code = "PRD-" + suffix, name, isActive = true }, adminToken);
        var productId = product.GetProperty("id").GetString()!;
        var item = await _fx.OkJsonAsync(HttpMethod.Post, "/api/app/crm/admin/price-list-items", new { priceListId, version, productId, unitPrice = price, isActive = true }, adminToken);
        return (productId, item.GetProperty("id").GetString()!);
    }

    private async Task<string> CreateSalespersonAsync(string adminToken, string token, string displayName)
    {
        var claims = CrmApiTestKit.Claims(token);
        var code = "SP-" + Guid.NewGuid().ToString("N")[..6];
        var sp = await _fx.OkJsonAsync(HttpMethod.Post, "/api/app/crm/admin/salespeople", new { code, displayName, userId = claims.UserId, membershipId = claims.MembershipId, isActive = true }, adminToken);
        return sp.GetProperty("id").GetString()!;
    }

    [Fact]
    public async Task Quotation_WhenDraftEditedAndApproved_EnforcesSnapshotsTotalsThresholdSoDAndIdempotency()
    {
        var (adminToken, _, _) = await _fx.CreateCrmUserAsync("crmadmin", "CrmAdmin");
        var (rahimToken, _, _) = await _fx.CreateCrmUserAsync("rahim", "CrmSalesperson");
        var (karimToken, _, _) = await _fx.CreateCrmUserAsync("karim", "CrmSalesperson");
        var (directorToken, directorUserId, directorMembershipId) = await _fx.CreateCrmUserAsync("director", "CrmSalesDirector");
        await CreateSalespersonAsync(adminToken, rahimToken, "Rahim");
        await CreateSalespersonAsync(adminToken, karimToken, "Karim");
        await CreateSalespersonAsync(adminToken, directorToken, "Director");
        var refs = await _fx.CreateReferenceAsync(adminToken);
        var customerId = refs.GetProperty("customer").GetProperty("id").GetString()!;
        var priceListId = refs.GetProperty("priceList").GetProperty("id").GetString()!;
        var sofa = await CreateProductWithPriceAsync(adminToken, priceListId, "Sofa", 60000m);
        var cushion = await CreateProductWithPriceAsync(adminToken, priceListId, "Cushion", 1500m);
        var exact = await CreateProductWithPriceAsync(adminToken, priceListId, "Exact100K", 100000m);
        var odd = await CreateProductWithPriceAsync(adminToken, priceListId, "Odd100001", 100001m);
        var half = await CreateProductWithPriceAsync(adminToken, priceListId, "Half", 50001m);

        var deal = await _fx.OkJsonAsync(HttpMethod.Post, "/api/app/crm/deals", new { customerId, expectedAmount = 80000m, title = "Living room" }, rahimToken);
        var dealId = deal.GetProperty("id").GetString()!;
        Assert.Equal("Open", deal.GetProperty("stage").GetString());
        var karimDealAccess = await _fx.ErrorJsonAsync(HttpMethod.Get, $"/api/app/crm/deals/{dealId}", null, karimToken);
        Assert.Equal(HttpStatusCode.NotFound, (HttpStatusCode)karimDealAccess.Status);
        Assert.Equal("RESOURCE_NOT_FOUND", karimDealAccess.Body.GetProperty("code").GetString());
        var rahimDeals = await _fx.OkJsonAsync(HttpMethod.Get, "/api/app/crm/deals?stage=Open", null, rahimToken);
        Assert.Contains(rahimDeals.GetProperty("items").EnumerateArray(), d => d.GetProperty("id").GetString() == dealId);
        var karimDeals = await _fx.OkJsonAsync(HttpMethod.Get, "/api/app/crm/deals?stage=Open&page=1&pageSize=200", null, karimToken);
        Assert.DoesNotContain(karimDeals.GetProperty("items").EnumerateArray(), d => d.GetProperty("id").GetString() == dealId);

        var quotation = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/deals/{dealId}/quotations", new { }, rahimToken);
        var qid = quotation.GetProperty("id").GetString()!;
        Assert.Equal("Draft", quotation.GetProperty("status").GetString());
        Assert.Equal("NotRequired", quotation.GetProperty("approvalStatus").GetString());
        Assert.Equal(1, quotation.GetProperty("versionNumber").GetInt32());

        foreach (var badQty in new object[] { 0, -2, 1.5 })
        {
            var bad = await _fx.ErrorJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{qid}/lines", new { productId = sofa.Id, quantity = badQty }, rahimToken);
            Assert.Equal(422, bad.Status);
            Assert.Equal("LINE_QUANTITY_INVALID", bad.Body.GetProperty("code").GetString());
        }

        var afterSofa = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{qid}/lines", new { productId = sofa.Id, quantity = 1, unitPrice = 1m }, rahimToken);
        Assert.Equal(60000m, afterSofa.GetProperty("totalAmount").GetDecimal());
        var sofaLine = afterSofa.GetProperty("lines").EnumerateArray().Single();
        Assert.Equal(60000m, sofaLine.GetProperty("unitPriceSnapshot").GetDecimal());
        Assert.Equal(60000m, sofaLine.GetProperty("lineTotal").GetDecimal());
        var sofaLineId = sofaLine.GetProperty("id").GetString()!;

        var afterCushion = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{qid}/lines", new { productId = cushion.Id, quantity = 2, unitPrice = 1m }, rahimToken);
        Assert.Equal(63000m, afterCushion.GetProperty("totalAmount").GetDecimal());
        var cushionLine = afterCushion.GetProperty("lines").EnumerateArray().Single(l => l.GetProperty("productId").GetString() == cushion.Id);
        Assert.Equal(1500m, cushionLine.GetProperty("unitPriceSnapshot").GetDecimal());
        Assert.Equal(3000m, cushionLine.GetProperty("lineTotal").GetDecimal());

        var badUpdate = await _fx.ErrorJsonAsync(HttpMethod.Patch, $"/api/app/crm/quotations/{qid}/lines/{sofaLineId}", new { quantity = 0 }, rahimToken);
        Assert.Equal(422, badUpdate.Status);
        var updatedLine = await _fx.OkJsonAsync(HttpMethod.Patch, $"/api/app/crm/quotations/{qid}/lines/{sofaLineId}", new { quantity = 1 }, rahimToken);
        Assert.Equal(63000m, updatedLine.GetProperty("totalAmount").GetDecimal());

        // Price list change must not alter Draft snapshots until explicit refresh.
        await _fx.OkJsonAsync(HttpMethod.Put, $"/api/app/crm/admin/price-list-items/{sofa.ItemId}", new { priceListId, version = 1, productId = sofa.Id, unitPrice = 65000m, isActive = true }, adminToken);
        var unchanged = await _fx.OkJsonAsync(HttpMethod.Get, $"/api/app/crm/quotations/{qid}", null, rahimToken);
        Assert.Equal(63000m, unchanged.GetProperty("totalAmount").GetDecimal());
        Assert.Equal(60000m, unchanged.GetProperty("lines").EnumerateArray().Single(l => l.GetProperty("productId").GetString() == sofa.Id).GetProperty("unitPriceSnapshot").GetDecimal());
        var preview = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{qid}/refresh-prices?apply=false", new { }, rahimToken);
        Assert.False(preview.GetProperty("applied").GetBoolean());
        Assert.Equal(63000m, preview.GetProperty("totalBefore").GetDecimal());
        Assert.Equal(68000m, preview.GetProperty("totalAfter").GetDecimal());
        Assert.Contains(preview.GetProperty("differences").EnumerateArray(), d => d.GetProperty("oldUnitPrice").GetDecimal() == 60000m && d.GetProperty("newUnitPrice").GetDecimal() == 65000m);
        var stillSame = await _fx.OkJsonAsync(HttpMethod.Get, $"/api/app/crm/quotations/{qid}", null, rahimToken);
        Assert.Equal(63000m, stillSame.GetProperty("totalAmount").GetDecimal());
        var applied = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{qid}/refresh-prices?apply=true", new { }, rahimToken);
        Assert.True(applied.GetProperty("applied").GetBoolean());
        Assert.Equal(68000m, applied.GetProperty("totalAfter").GetDecimal());
        Assert.Equal(68000m, applied.GetProperty("quotation").GetProperty("totalAmount").GetDecimal());
        Assert.Equal(65000m, applied.GetProperty("quotation").GetProperty("lines").EnumerateArray().Single(l => l.GetProperty("productId").GetString() == sofa.Id).GetProperty("unitPriceSnapshot").GetDecimal());

        // Exactly 100,000 is not above threshold; send idempotency replay returns original result and one audit row.
        var exactDeal = await _fx.OkJsonAsync(HttpMethod.Post, "/api/app/crm/deals", new { customerId, expectedAmount = 100000m }, rahimToken);
        var exactQuote = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/deals/{exactDeal.GetProperty("id").GetString()}/quotations", new { }, rahimToken);
        var exactQid = exactQuote.GetProperty("id").GetString()!;
        await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{exactQid}/lines", new { productId = exact.Id, quantity = 1 }, rahimToken);
        var sendKey = "send-" + Guid.NewGuid().ToString("N");
        var sent = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{exactQid}/send", new { }, rahimToken, sendKey);
        Assert.Equal("Sent", sent.GetProperty("status").GetString());
        var sentAt = sent.GetProperty("sentAtUtc").GetDateTime();
        var validUntil = sent.GetProperty("validUntilUtc").GetDateTime();
        Assert.Equal(TimeSpan.FromDays(15), validUntil - sentAt);
        var replay = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{exactQid}/send", new { }, rahimToken, sendKey);
        Assert.Equal(validUntil, replay.GetProperty("validUntilUtc").GetDateTime());
        var audit = await _fx.OkJsonAsync(HttpMethod.Get, $"/api/app/crm/quotations/{exactQid}/audit", null, rahimToken);
        Assert.Equal(1, audit.EnumerateArray().Count(a => a.GetProperty("action").GetString() == "crm.quotation.send" && a.GetProperty("resourceId").GetString() == exactQid));

        // Above threshold requires Director approval; separation of duties; reject requires comment; approval binds hash.
        var overDeal = await _fx.OkJsonAsync(HttpMethod.Post, "/api/app/crm/deals", new { customerId, expectedAmount = 100001m }, rahimToken);
        var overQuote = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/deals/{overDeal.GetProperty("id").GetString()}/quotations", new { }, rahimToken);
        var overQid = overQuote.GetProperty("id").GetString()!;
        var overAfterLine = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{overQid}/lines", new { productId = odd.Id, quantity = 1 }, rahimToken);
        Assert.Equal(100001m, overAfterLine.GetProperty("totalAmount").GetDecimal());
        var required = await _fx.ErrorJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{overQid}/send", new { }, rahimToken);
        Assert.Equal(409, required.Status);
        Assert.Equal("APPROVAL_REQUIRED", required.Body.GetProperty("code").GetString());
        await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{overQid}/submit-for-approval", new { comment = "Please approve" }, rahimToken);
        var pendingSend = await _fx.ErrorJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{overQid}/send", new { }, rahimToken);
        Assert.Equal("APPROVAL_PENDING", pendingSend.Body.GetProperty("code").GetString());
        var salesApprove = await _fx.ErrorJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{overQid}/approve", new { }, rahimToken);
        Assert.Equal(403, salesApprove.Status);
        var rejectNoComment = await _fx.ErrorJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{overQid}/reject-approval", new { }, directorToken);
        Assert.Equal(422, rejectNoComment.Status);
        var rejected = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{overQid}/reject-approval", new { comment = "Margin too low" }, directorToken);
        Assert.Equal("Rejected", rejected.GetProperty("approvalStatus").GetString());
        var sendRejected = await _fx.ErrorJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{overQid}/send", new { }, rahimToken);
        Assert.Equal("APPROVAL_REJECTED", sendRejected.Body.GetProperty("code").GetString());
        var resubmitted = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{overQid}/submit-for-approval", new { comment = "Revised margin" }, rahimToken);
        Assert.Equal(2, resubmitted.GetProperty("approvals").GetArrayLength());
        var currentHash = resubmitted.GetProperty("contentHash").GetString();
        var staleApprove = await _fx.ErrorJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{overQid}/approve", new { expectedContentHash = "deadbeef" }, directorToken);
        Assert.Equal(409, staleApprove.Status);
        Assert.Equal("APPROVAL_STALE", staleApprove.Body.GetProperty("code").GetString());
        var approveKey = "approve-" + Guid.NewGuid().ToString("N");
        var approved = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{overQid}/approve", new { expectedContentHash = currentHash, comment = "OK" }, directorToken, approveKey);
        Assert.Equal("Approved", approved.GetProperty("approvalStatus").GetString());
        var approvedAgain = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{overQid}/approve", new { expectedContentHash = currentHash, comment = "OK" }, directorToken, approveKey);
        Assert.Equal(approved.GetProperty("approvalStatus").GetString(), approvedAgain.GetProperty("approvalStatus").GetString());
        var reusedKey = await _fx.ErrorJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{overQid}/approve", new { expectedContentHash = currentHash, comment = "Different" }, directorToken, approveKey);
        Assert.Equal(409, reusedKey.Status);
        Assert.Equal("IDEMPOTENCY_KEY_REUSED", reusedKey.Body.GetProperty("code").GetString());
        var approvedSend = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{overQid}/send", new { }, rahimToken);
        Assert.Equal("Sent", approvedSend.GetProperty("status").GetString());

        // Changing approved content invalidates approval even when new total is below threshold.
        var draftDeal = await _fx.OkJsonAsync(HttpMethod.Post, "/api/app/crm/deals", new { customerId, expectedAmount = 150002m }, rahimToken);
        var draftQuote = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/deals/{draftDeal.GetProperty("id").GetString()}/quotations", new { }, rahimToken);
        var draftQid = draftQuote.GetProperty("id").GetString()!;
        var withOdd = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{draftQid}/lines", new { productId = odd.Id, quantity = 1 }, rahimToken);
        var withHalf = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{draftQid}/lines", new { productId = half.Id, quantity = 1 }, rahimToken);
        Assert.Equal(150002m, withHalf.GetProperty("totalAmount").GetDecimal());
        await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{draftQid}/submit-for-approval", new { }, rahimToken);
        var hash = (await _fx.OkJsonAsync(HttpMethod.Get, $"/api/app/crm/quotations/{draftQid}", null, rahimToken)).GetProperty("contentHash").GetString();
        await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{draftQid}/approve", new { expectedContentHash = hash }, directorToken);
        var oddLineId = withOdd.GetProperty("lines").EnumerateArray().Single(l => l.GetProperty("productId").GetString() == odd.Id).GetProperty("id").GetString()!;
        var lowered = await _fx.OkJsonAsync(HttpMethod.Delete, $"/api/app/crm/quotations/{draftQid}/lines/{oddLineId}", null, rahimToken);
        Assert.Equal(50001m, lowered.GetProperty("totalAmount").GetDecimal());
        Assert.Equal("NotRequired", lowered.GetProperty("approvalStatus").GetString());
        Assert.True(lowered.GetProperty("lastApprovalInvalidated").GetBoolean());
        var staleSend = await _fx.ErrorJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{draftQid}/send", new { }, rahimToken);
        Assert.Equal(409, staleSend.Status);
        Assert.Equal("APPROVAL_STALE", staleSend.Body.GetProperty("code").GetString());

        // Stale approve after content change.
        var staleDeal = await _fx.OkJsonAsync(HttpMethod.Post, "/api/app/crm/deals", new { customerId, expectedAmount = 150002m }, rahimToken);
        var staleQuote = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/deals/{staleDeal.GetProperty("id").GetString()}/quotations", new { }, rahimToken);
        var staleQid = staleQuote.GetProperty("id").GetString()!;
        var sOdd = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{staleQid}/lines", new { productId = odd.Id, quantity = 1 }, rahimToken);
        await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{staleQid}/lines", new { productId = half.Id, quantity = 1 }, rahimToken);
        await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{staleQid}/submit-for-approval", new { }, rahimToken);
        var sOddLineId = sOdd.GetProperty("lines").EnumerateArray().Single(l => l.GetProperty("productId").GetString() == odd.Id).GetProperty("id").GetString()!;
        await _fx.OkJsonAsync(HttpMethod.Delete, $"/api/app/crm/quotations/{staleQid}/lines/{sOddLineId}", null, rahimToken);
        var approveStale = await _fx.ErrorJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{staleQid}/approve", new { }, directorToken);
        Assert.Equal(409, approveStale.Status);
        Assert.Equal("APPROVAL_STALE", approveStale.Body.GetProperty("code").GetString());

        // Director who created the quotation cannot approve it (separation of duties).
        var directorDeal = await _fx.OkJsonAsync(HttpMethod.Post, "/api/app/crm/deals", new { customerId, expectedAmount = 100001m }, directorToken);
        var directorQuote = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/deals/{directorDeal.GetProperty("id").GetString()}/quotations", new { }, directorToken);
        var directorQid = directorQuote.GetProperty("id").GetString()!;
        await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{directorQid}/lines", new { productId = odd.Id, quantity = 1 }, directorToken);
        await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{directorQid}/submit-for-approval", new { }, directorToken);
        var selfApprove = await _fx.ErrorJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{directorQid}/approve", new { }, directorToken);
        Assert.Equal(403, selfApprove.Status);
        Assert.Equal("APPROVER_IS_CREATOR", selfApprove.Body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Deal_WhenLostReassignedOrClosed_EnforcesReasonsFinalityAndDirectorReassignment()
    {
        var (adminToken, _, _) = await _fx.CreateCrmUserAsync("crmadmin", "CrmAdmin");
        var (rahimToken, _, _) = await _fx.CreateCrmUserAsync("rahim", "CrmSalesperson");
        var (karimToken, _, _) = await _fx.CreateCrmUserAsync("karim", "CrmSalesperson");
        var (directorToken, _, _) = await _fx.CreateCrmUserAsync("director", "CrmSalesDirector");
        var rahimSp = await CreateSalespersonAsync(adminToken, rahimToken, "Rahim");
        var karimSp = await CreateSalespersonAsync(adminToken, karimToken, "Karim");
        await CreateSalespersonAsync(adminToken, directorToken, "Director");
        var refs = await _fx.CreateReferenceAsync(adminToken);
        var customerId = refs.GetProperty("customer").GetProperty("id").GetString()!;
        var priceListId = refs.GetProperty("priceList").GetProperty("id").GetString()!;
        var product = await CreateProductWithPriceAsync(adminToken, priceListId, "Desk", 22000m);

        var deal = await _fx.OkJsonAsync(HttpMethod.Post, "/api/app/crm/deals", new { customerId, expectedAmount = 22000m }, rahimToken);
        var dealId = deal.GetProperty("id").GetString()!;
        var quote = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/deals/{dealId}/quotations", new { }, rahimToken);
        var quoteId = quote.GetProperty("id").GetString()!;
        await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{quoteId}/lines", new { productId = product.Id, quantity = 1 }, rahimToken);
        await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{quoteId}/send", new { }, rahimToken);
        var draftQuote = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/deals/{dealId}/quotations", new { }, rahimToken);
        var draftId = draftQuote.GetProperty("id").GetString()!;

        var wonPatch = await _fx.ErrorJsonAsync(HttpMethod.Patch, $"/api/app/crm/deals/{dealId}", new { stage = "Won" }, rahimToken);
        Assert.Equal(409, wonPatch.Status);
        Assert.Equal("DEAL_WON_BY_ACCEPTANCE_ONLY", wonPatch.Body.GetProperty("code").GetString());

        var blankReason = await _fx.ErrorJsonAsync(HttpMethod.Post, $"/api/app/crm/deals/{dealId}/mark-lost", new { reasonCode = "" }, rahimToken);
        Assert.Equal(422, blankReason.Status);
        Assert.Equal("LOST_REASON_REQUIRED", blankReason.Body.GetProperty("code").GetString());
        var otherNoText = await _fx.ErrorJsonAsync(HttpMethod.Post, $"/api/app/crm/deals/{dealId}/mark-lost", new { reasonCode = "Other" }, rahimToken);
        Assert.Equal(422, otherNoText.Status);
        var reassignBySales = await _fx.ErrorJsonAsync(HttpMethod.Post, $"/api/app/crm/deals/{dealId}/reassign", new { ownerSalespersonId = karimSp, reason = "Move" }, rahimToken);
        Assert.Equal(403, reassignBySales.Status);
        var reassign = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/deals/{dealId}/reassign", new { ownerSalespersonId = karimSp, reason = "Territory change" }, directorToken);
        Assert.Equal(karimSp, reassign.GetProperty("ownerSalespersonId").GetString());
        // New owner Karim can now mark Lost; Rahim gets 404.
        var oldOwnerLost = await _fx.ErrorJsonAsync(HttpMethod.Post, $"/api/app/crm/deals/{dealId}/mark-lost", new { reasonCode = "PriceTooHigh" }, rahimToken);
        Assert.Equal(404, oldOwnerLost.Status);
        var lost = await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/deals/{dealId}/mark-lost", new { reasonCode = "PriceTooHigh" }, karimToken);
        Assert.Equal("Lost", lost.GetProperty("stage").GetString());
        Assert.Equal("PriceTooHigh", lost.GetProperty("lostReasonCode").GetString());
        var quotes = await _fx.OkJsonAsync(HttpMethod.Get, $"/api/app/crm/deals/{dealId}/quotations", null, karimToken);
        var sentVersion = quotes.EnumerateArray().Single(q => q.GetProperty("id").GetString() == quoteId);
        var draftVersion = quotes.EnumerateArray().Single(q => q.GetProperty("id").GetString() == draftId);
        Assert.Equal("Withdrawn", sentVersion.GetProperty("status").GetString());
        Assert.Equal("DealLost", sentVersion.GetProperty("withdrawalReason").GetString());
        Assert.Equal("Cancelled", draftVersion.GetProperty("status").GetString());
        Assert.Equal("DealLost", draftVersion.GetProperty("cancelReason").GetString());
        var reopen = await _fx.ErrorJsonAsync(HttpMethod.Patch, $"/api/app/crm/deals/{dealId}", new { stage = "Open" }, directorToken);
        Assert.Equal(409, reopen.Status);
        Assert.Equal("REOPEN_NOT_ALLOWED", reopen.Body.GetProperty("code").GetString());
        var newVersion = await _fx.ErrorJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{draftId}/create-version", new { }, karimToken);
        Assert.Equal(409, newVersion.Status);
        var acceptLost = await _fx.ErrorJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{quoteId}/accept", new { evidenceType = "SignedCopy", evidenceReference = "E1", channel = "SignedCopy" }, karimToken);
        Assert.Equal(409, acceptLost.Status);
        Assert.Equal("DEAL_ALREADY_CLOSED", acceptLost.Body.GetProperty("code").GetString());

        // Director reassign to inactive owner rejected.
        var inactiveUser = await _fx.CreateCrmUserAsync("inactive", "CrmSalesperson");
        var inactiveSp = await _fx.OkJsonAsync(HttpMethod.Post, "/api/app/crm/admin/salespeople", new { code = "SP-INACT-" + Guid.NewGuid().ToString("N")[..6], displayName = "Inactive", userId = inactiveUser.UserId, membershipId = inactiveUser.MembershipId, isActive = false }, adminToken);
        var deal2 = await _fx.OkJsonAsync(HttpMethod.Post, "/api/app/crm/deals", new { customerId, expectedAmount = 1000m }, rahimToken);
        var reassignInactive = await _fx.ErrorJsonAsync(HttpMethod.Post, $"/api/app/crm/deals/{deal2.GetProperty("id").GetString()}/reassign", new { ownerSalespersonId = inactiveSp.GetProperty("id").GetString(), reason = "Try" }, directorToken);
        Assert.Equal(422, reassignInactive.Status);
        Assert.Equal("OWNER_INACTIVE", reassignInactive.Body.GetProperty("code").GetString());
    }
}
