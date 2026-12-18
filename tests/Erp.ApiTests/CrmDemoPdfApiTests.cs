using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using Erp.Domain.Entities;
using Erp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using UglyToad.PdfPig;
using Xunit;

namespace Erp.ApiTests;

[Collection("api")]
public class CrmDemoPdfApiTests
{
    private readonly ApiTestFixture _fx;
    public CrmDemoPdfApiTests(ApiTestFixture fx) { _fx = fx; }

    private async Task<string> DealIdByTitleAsync(string token, string title)
    {
        var deals = await _fx.OkJsonAsync(HttpMethod.Get, $"/api/app/crm/deals?search={Uri.EscapeDataString(title)}&page=1&pageSize=200", null, token);
        return deals.GetProperty("items").EnumerateArray().Single(d => d.GetProperty("title").GetString() == title).GetProperty("id").GetString()!;
    }

    private async Task<(byte[] Bytes, HttpResponseMessage Response)> DownloadAsync(string token, string path, string? locale = null)
    {
        var req = new HttpRequestMessage(HttpMethod.Get, path);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (!string.IsNullOrWhiteSpace(locale)) req.Headers.TryAddWithoutValidation("X-Locale", locale);
        var res = await _fx.CreateClient().SendAsync(req);
        return (await res.Content.ReadAsByteArrayAsync(), res);
    }

    [Fact]
    public async Task AcmeScenario_WhenSeeded_GeneratesExactDashboardPdfSnapshotsQueuedNotificationsAndIdempotency()
    {
        var (tenantId, ownerEmail, ownerToken) = await _fx.ProvisionTenantAsync("ACME");
        Assert.Contains("@example.test", ownerEmail);

        var seed = await _fx.OkJsonAsync(HttpMethod.Post, "/api/app/crm/admin/demo-data", new { profile = "AcmeScenario", reset = false }, ownerToken);
        Assert.False(seed.GetProperty("alreadySeeded").GetBoolean());
        var created = seed.GetProperty("created");
        Assert.Equal(4, created.GetProperty("customers").GetInt32());
        Assert.Equal(13, created.GetProperty("products").GetInt32());
        Assert.True(created.GetProperty("deals").GetInt32() >= 30);
        Assert.True(created.GetProperty("quotations").GetInt32() >= 33);
        Assert.True(created.GetProperty("approvals").GetInt32() >= 4);
        Assert.True(created.GetProperty("evidence").GetInt32() >= 7);

        var again = await _fx.OkJsonAsync(HttpMethod.Post, "/api/app/crm/admin/demo-data", new { profile = "AcmeScenario", reset = false }, ownerToken);
        Assert.True(again.GetProperty("alreadySeeded").GetBoolean());
        Assert.Equal(0, again.GetProperty("created").EnumerateObject().Sum(p => p.Value.GetInt32()));

        var directorToken = await _fx.CreateTenantUserTokenAsync(tenantId, ownerToken, "director", "CrmSalesDirector");
        var salesToken = await _fx.CreateTenantUserTokenAsync(tenantId, ownerToken, "rahim", "CrmSalesperson");

        var dashboard = await _fx.OkJsonAsync(HttpMethod.Get, "/api/app/crm/dashboard/director?month=2026-12", null, directorToken);
        Assert.Equal("2026-12", dashboard.GetProperty("month").GetString());
        Assert.Equal(7, dashboard.GetProperty("dealsWonCount").GetInt32());
        Assert.Equal(420000m, dashboard.GetProperty("totalWonValue").GetDecimal());
        Assert.Equal(7, dashboard.GetProperty("acceptedCount").GetInt32());
        Assert.Equal(18, dashboard.GetProperty("sentCount").GetInt32());
        Assert.Equal("7 of 18", dashboard.GetProperty("acceptedOfSent").GetString());
        Assert.True(dashboard.GetProperty("outstandingPipeline").GetDecimal() > 0m);
        Assert.Equal(5, dashboard.GetProperty("lostByReason").EnumerateObject().Count());
        Assert.True(dashboard.GetProperty("needsReassignment").GetInt32() >= 1);

        var drill = await _fx.OkJsonAsync(HttpMethod.Get, "/api/app/crm/dashboard/director/drill?metric=deals-won&month=2026-12", null, directorToken);
        Assert.Equal(7, drill.GetProperty("totalCount").GetInt32());
        Assert.Equal(7, drill.GetProperty("items").GetArrayLength());
        var drillNeeds = await _fx.OkJsonAsync(HttpMethod.Get, "/api/app/crm/dashboard/director/drill?metric=needs-reassignment", null, directorToken);
        Assert.True(drillNeeds.GetProperty("items").GetArrayLength() >= 1);
        var salesDashboard = await _fx.ErrorJsonAsync(HttpMethod.Get, "/api/app/crm/dashboard/director?month=2026-12", null, salesToken);
        Assert.Equal(403, salesDashboard.Status);
        var ownerDashboard = await _fx.ErrorJsonAsync(HttpMethod.Get, "/api/app/crm/dashboard/director?month=2026-12", null, ownerToken);
        Assert.Equal(403, ownerDashboard.Status);

        // PDF from snapshots: Draft has DRAFT watermark; Sent version was snapshotted at 60,000 even though current price is 65,000.
        var scenario2DealId = await DealIdByTitleAsync(directorToken, "Scenario 2 price refresh draft");
        var scenario2Versions = await _fx.OkJsonAsync(HttpMethod.Get, $"/api/app/crm/deals/{scenario2DealId}/quotations", null, directorToken);
        var scenario2QuoteId = scenario2Versions.EnumerateArray().Single().GetProperty("id").GetString()!;
        var draftPdf = await DownloadAsync(directorToken, $"/api/app/crm/quotations/{scenario2QuoteId}/pdf");
        Assert.Equal(HttpStatusCode.OK, draftPdf.Response.StatusCode);
        Assert.Equal("application/pdf", draftPdf.Response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("attachment", draftPdf.Response.Content.Headers.ContentDisposition?.DispositionType ?? "attachment");
        var hashHeader = draftPdf.Response.Headers.GetValues("X-Content-Hash").Single();
        Assert.Equal(Convert.ToHexString(SHA256.HashData(draftPdf.Bytes)).ToLowerInvariant(), hashHeader);
        using (var pdf = PdfDocument.Open(draftPdf.Bytes))
        {
            var text = pdf.GetPage(1).Text;
            Assert.Contains("DRAFT", text);
            Assert.Contains("60,000", text);
            Assert.DoesNotContain("65,000", text);
        }
        var pdfSecond = await DownloadAsync(directorToken, $"/api/app/crm/quotations/{scenario2QuoteId}/pdf");
        Assert.Equal(hashHeader, pdfSecond.Response.Headers.GetValues("X-Content-Hash").Single());
        Assert.Equal(Convert.ToHexString(SHA256.HashData(pdfSecond.Bytes)).ToLowerInvariant(), hashHeader);
        var karimToken = await _fx.CreateTenantUserTokenAsync(tenantId, ownerToken, "karim", "CrmSalesperson");

        // After the Draft becomes Sent, the stale DRAFT-watermarked artifact must be regenerated without the watermark.
        await _fx.OkJsonAsync(HttpMethod.Post, $"/api/app/crm/quotations/{scenario2QuoteId}/send", new { }, directorToken);
        var sentPdf = await DownloadAsync(directorToken, $"/api/app/crm/quotations/{scenario2QuoteId}/pdf");
        Assert.Equal(HttpStatusCode.OK, sentPdf.Response.StatusCode);
        var sentHashHeader = sentPdf.Response.Headers.GetValues("X-Content-Hash").Single();
        Assert.NotEqual(hashHeader, sentHashHeader);
        using (var pdf = PdfDocument.Open(sentPdf.Bytes))
        {
            var text = pdf.GetPage(1).Text;
            Assert.DoesNotContain("DRAFT", text);
            Assert.Contains("60,000", text);
        }

        var crossOwnerPdf = await _fx.ErrorJsonAsync(HttpMethod.Get, $"/api/app/crm/quotations/{scenario2QuoteId}/pdf", null, karimToken);
        Assert.Equal(404, crossOwnerPdf.Status);

        var wonDealId = await DealIdByTitleAsync(directorToken, "Premium sofa pair (high value)");
        var wonVersions = await _fx.OkJsonAsync(HttpMethod.Get, $"/api/app/crm/deals/{wonDealId}/quotations", null, directorToken);
        var accepted = wonVersions.EnumerateArray().Single(v => v.GetProperty("status").GetString() == "Accepted");
        var acceptedPdf = await DownloadAsync(directorToken, $"/api/app/crm/quotations/{accepted.GetProperty("id").GetString()}/pdf");
        Assert.Equal(HttpStatusCode.OK, acceptedPdf.Response.StatusCode);
        using (var pdf = PdfDocument.Open(acceptedPdf.Bytes))
        {
            var text = pdf.GetPage(1).Text;
            Assert.DoesNotContain("DRAFT", text);
            Assert.Contains("1,20,000", text);
        }
        var bnPdf = await DownloadAsync(directorToken, $"/api/app/crm/quotations/{accepted.GetProperty("id").GetString()}/pdf", "bn-BD");
        Assert.Equal(HttpStatusCode.OK, bnPdf.Response.StatusCode);
        Assert.NotEqual(hashHeader, bnPdf.Response.Headers.GetValues("X-Content-Hash").Single());
        using (var pdf = PdfDocument.Open(bnPdf.Bytes))
            Assert.Matches("[\\u0980-\\u09FF]", pdf.GetPage(1).Text);
        using (var scope = _fx.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
            var decisionText = await db.LocalizationResources.IgnoreQueryFilters()
                .Where(r => r.Module == "CRM" && r.Locale == "bn-BD" && r.ResourceKey == "crm.decision.approved")
                .Select(r => r.Text).FirstAsync();
            Assert.Matches("[\\u0980-\\u09FF]", decisionText);
        }

        // Queued email/notifications exist (not sent inline).
        using (var scope = _fx.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
            var tid = Guid.Parse(tenantId);
            var queued = await db.EmailQueueMessages.IgnoreQueryFilters().CountAsync(e => e.TenantId == tid && e.TemplateKey.StartsWith("Crm"));
            var notifications = await db.NotificationMessages.IgnoreQueryFilters().CountAsync(n => n.TenantId == tid && n.TemplateKey.StartsWith("Crm"));
            Assert.True(queued >= 1);
            Assert.True(notifications >= 1);
            Assert.True(await db.CrmCustomers.IgnoreQueryFilters().CountAsync(c => c.TenantId == tid) == 4);
            Assert.True(await db.CrmQuotations.IgnoreQueryFilters().CountAsync(q => q.TenantId == tid) == created.GetProperty("quotations").GetInt32());
        }
    }
}
