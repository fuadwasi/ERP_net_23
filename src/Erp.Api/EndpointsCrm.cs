using Erp.Application;
using Erp.Modules.Crm.Application;

namespace Erp.Api;

public static class EndpointsCrm
{
    public static void MapCrm(this WebApplication app)
    {
        var crm = app.MapGroup("/api/app/crm");

        // Reference reads
        crm.MapGet("/customers", async (HttpContext ctx, CrmService svc, string? search, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.ListCustomersAsync(ctx.RequireTenant(), search, ct));
        });
        crm.MapGet("/products", async (HttpContext ctx, CrmService svc, string? search, Guid? priceList, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.ListProductsAsync(ctx.RequireTenant(), search, priceList, ct));
        });
        crm.MapGet("/price-lists", async (HttpContext ctx, CrmService svc, string? search, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.ListPriceListsAsync(ctx.RequireTenant(), search, ct));
        });
        crm.MapGet("/price-list-items", async (HttpContext ctx, CrmService svc, Guid? priceListId, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.ListPriceListItemsAsync(ctx.RequireTenant(), priceListId, ct));
        });
        crm.MapGet("/salespeople", async (HttpContext ctx, CrmService svc, string? search, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.ListSalespeopleAsync(ctx.RequireTenant(), search, ct));
        });

        // Reference administration
        var admin = crm.MapGroup("/admin");
        admin.MapPost("/customers", async (CrmCustomerRequest req, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            var dto = await svc.CreateCustomerAsync(ctx.RequireTenant(), req, ct);
            return Results.Created($"/api/app/crm/customers/{dto.Id}", dto);
        });
        admin.MapPut("/customers/{id:guid}", async (Guid id, CrmCustomerRequest req, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.UpdateCustomerAsync(ctx.RequireTenant(), id, req, ct));
        });
        admin.MapDelete("/customers/{id:guid}", async (Guid id, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            await svc.DeleteCustomerAsync(ctx.RequireTenant(), id, ct);
            return Results.Ok(new { deleted = true, id });
        });
        admin.MapPost("/products", async (CrmProductRequest req, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            var dto = await svc.CreateProductAsync(ctx.RequireTenant(), req, ct);
            return Results.Created($"/api/app/crm/products/{dto.Id}", dto);
        });
        admin.MapPut("/products/{id:guid}", async (Guid id, CrmProductRequest req, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.UpdateProductAsync(ctx.RequireTenant(), id, req, ct));
        });
        admin.MapDelete("/products/{id:guid}", async (Guid id, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            await svc.DeleteProductAsync(ctx.RequireTenant(), id, ct);
            return Results.Ok(new { deleted = true, id });
        });
        admin.MapPost("/price-lists", async (CrmPriceListRequest req, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            var dto = await svc.CreatePriceListAsync(ctx.RequireTenant(), req, ct);
            return Results.Created($"/api/app/crm/price-lists/{dto.Id}", dto);
        });
        admin.MapPut("/price-lists/{id:guid}", async (Guid id, CrmPriceListRequest req, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.UpdatePriceListAsync(ctx.RequireTenant(), id, req, ct));
        });
        admin.MapDelete("/price-lists/{id:guid}", async (Guid id, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            await svc.DeletePriceListAsync(ctx.RequireTenant(), id, ct);
            return Results.Ok(new { deleted = true, id });
        });
        admin.MapPost("/price-list-items", async (CrmPriceListItemRequest req, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            var dto = await svc.CreatePriceListItemAsync(ctx.RequireTenant(), req, ct);
            return Results.Created($"/api/app/crm/price-list-items/{dto.Id}", dto);
        });
        admin.MapPut("/price-list-items/{id:guid}", async (Guid id, CrmPriceListItemRequest req, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.UpdatePriceListItemAsync(ctx.RequireTenant(), id, req, ct));
        });
        admin.MapDelete("/price-list-items/{id:guid}", async (Guid id, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            await svc.DeletePriceListItemAsync(ctx.RequireTenant(), id, ct);
            return Results.Ok(new { deleted = true, id });
        });
        admin.MapPost("/salespeople", async (CrmSalespersonRequest req, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            var dto = await svc.CreateSalespersonAsync(ctx.RequireTenant(), req, ct);
            return Results.Created($"/api/app/crm/salespeople/{dto.Id}", dto);
        });
        admin.MapPut("/salespeople/{id:guid}", async (Guid id, CrmSalespersonRequest req, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.UpdateSalespersonAsync(ctx.RequireTenant(), id, req, ct));
        });
        admin.MapDelete("/salespeople/{id:guid}", async (Guid id, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            await svc.DeleteSalespersonAsync(ctx.RequireTenant(), id, ct);
            return Results.Ok(new { deleted = true, id });
        });
        admin.MapGet("/settings", async (HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.GetSettingsAsync(ctx.RequireTenant(), ct));
        });
        admin.MapPut("/settings", async (CrmSettingsUpdateRequest req, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.UpdateSettingsAsync(ctx.RequireTenant(), req, ct));
        });
        admin.MapPost("/demo-data", async (CrmDemoSeedRequest req, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.SeedDemoDataAsync(ctx.RequireTenant(), req, ct));
        });

        // Deals
        crm.MapPost("/deals", async (CrmDealCreateRequest req, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            var dto = await svc.CreateDealAsync(ctx.RequireTenant(), req, ct);
            return Results.Created($"/api/app/crm/deals/{dto.Id}", dto);
        });
        crm.MapGet("/deals", async (HttpContext ctx, CrmService svc, int? page, int? pageSize, string? stage, Guid? customerId, string? search, string? sortBy, string? sortDir, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.ListDealsAsync(ctx.RequireTenant(), page ?? 1, pageSize ?? 50, stage, customerId, search, sortBy, sortDir, ct));
        });
        crm.MapGet("/deals/{id:guid}", async (Guid id, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.GetDealAsync(ctx.RequireTenant(), id, ct));
        });
        crm.MapPatch("/deals/{id:guid}", async (Guid id, CrmDealUpdateRequest req, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.UpdateDealAsync(ctx.RequireTenant(), id, req, ct));
        });
        crm.MapPost("/deals/{id:guid}/mark-lost", async (Guid id, CrmDealLostRequest req, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.MarkDealLostAsync(ctx.RequireTenant(), id, req, ct));
        });
        crm.MapPost("/deals/{id:guid}/reassign", async (Guid id, CrmDealReassignRequest req, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.ReassignDealAsync(ctx.RequireTenant(), id, req, ct));
        });
        crm.MapGet("/deals/{id:guid}/quotations", async (Guid id, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.GetDealQuotationsAsync(ctx.RequireTenant(), id, ct));
        });
        crm.MapGet("/deals/{id:guid}/audit", async (Guid id, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.GetDealAuditAsync(ctx.RequireTenant(), id, ct));
        });

        // Quotations
        crm.MapPost("/deals/{dealId:guid}/quotations", async (Guid dealId, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            var dto = await svc.CreateQuotationAsync(ctx.RequireTenant(), dealId, ct);
            return Results.Created($"/api/app/crm/quotations/{dto.Id}", dto);
        });
        crm.MapGet("/quotations", async (HttpContext ctx, CrmService svc, int? page, int? pageSize, string? status, Guid? dealId, string? search, string? sortBy, string? sortDir, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.ListQuotationsAsync(ctx.RequireTenant(), page ?? 1, pageSize ?? 50, status, dealId, search, sortBy, sortDir, ct));
        });
        crm.MapGet("/quotations/expiring", async (HttpContext ctx, CrmService svc, int? days, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.ListExpiringAsync(ctx.RequireTenant(), days, ct));
        });
        crm.MapGet("/quotations/{id:guid}", async (Guid id, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.GetQuotationAsync(ctx.RequireTenant(), id, ct));
        });
        crm.MapPost("/quotations/{id:guid}/lines", async (Guid id, CrmLineAddRequest req, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Created($"/api/app/crm/quotations/{id}", await svc.AddLineAsync(ctx.RequireTenant(), id, req, ct));
        });
        crm.MapPatch("/quotations/{id:guid}/lines/{lineId:guid}", async (Guid id, Guid lineId, CrmLineUpdateRequest req, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.UpdateLineAsync(ctx.RequireTenant(), id, lineId, req, ct));
        });
        crm.MapDelete("/quotations/{id:guid}/lines/{lineId:guid}", async (Guid id, Guid lineId, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.DeleteLineAsync(ctx.RequireTenant(), id, lineId, ct));
        });
        crm.MapPost("/quotations/{id:guid}/refresh-prices", async (Guid id, HttpContext ctx, CrmService svc, bool? apply, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.RefreshPricesAsync(ctx.RequireTenant(), id, apply ?? false, ct));
        });
        crm.MapPost("/quotations/{id:guid}/submit-for-approval", async (Guid id, CrmQuotationSubmitRequest? req, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.SubmitForApprovalAsync(ctx.RequireTenant(), id, req, ct));
        });
        crm.MapPost("/quotations/{id:guid}/approve", async (Guid id, CrmApprovalDecisionRequest? req, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            var key = ctx.Request.Headers["Idempotency-Key"].FirstOrDefault() ?? ctx.Request.Query["idempotencyKey"].FirstOrDefault();
            return Results.Ok(await svc.ApproveAsync(ctx.RequireTenant(), id, req, key, ct));
        });
        crm.MapPost("/quotations/{id:guid}/reject-approval", async (Guid id, CrmApprovalDecisionRequest? req, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.RejectApprovalAsync(ctx.RequireTenant(), id, req, ct));
        });
        crm.MapPost("/quotations/{id:guid}/send", async (Guid id, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            var key = ctx.Request.Headers["Idempotency-Key"].FirstOrDefault() ?? ctx.Request.Query["idempotencyKey"].FirstOrDefault();
            return Results.Ok(await svc.SendAsync(ctx.RequireTenant(), id, key, ct));
        });
        crm.MapPost("/quotations/{id:guid}/accept", async (Guid id, CrmAcceptRequest? req, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            var key = ctx.Request.Headers["Idempotency-Key"].FirstOrDefault() ?? ctx.Request.Query["idempotencyKey"].FirstOrDefault();
            return Results.Ok(await svc.AcceptAsync(ctx.RequireTenant(), id, req, key, ct));
        });
        crm.MapPost("/quotations/{id:guid}/reject", async (Guid id, CrmRejectQuotationRequest? req, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.RejectQuotationAsync(ctx.RequireTenant(), id, req, ct));
        });
        crm.MapPost("/quotations/{id:guid}/withdraw", async (Guid id, CrmWithdrawRequest? req, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.WithdrawAsync(ctx.RequireTenant(), id, req, ct));
        });
        crm.MapPost("/quotations/{id:guid}/discard", async (Guid id, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.DiscardAsync(ctx.RequireTenant(), id, ct));
        });
        crm.MapPost("/quotations/{id:guid}/create-version", async (Guid id, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.CreateVersionAsync(ctx.RequireTenant(), id, ct));
        });
        crm.MapGet("/quotations/{id:guid}/pdf", async (Guid id, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            var tenantId = ctx.RequireTenant();
            var locale = await ctx.ResolveLocaleAsync(tenantId, ctx.RequestServices.GetRequiredService<ITenantContext>().UserId, ct);
            var pdf = await svc.GetQuotationPdfAsync(tenantId, id, locale, ct);
            ctx.Response.Headers["X-Content-Hash"] = pdf.ContentHash;
            ctx.Response.Headers["X-Pdf-Hash"] = pdf.ContentHash;
            ctx.Response.Headers["ETag"] = "\"" + pdf.ContentHash + "\"";
            return Results.File(pdf.Content, "application/pdf", pdf.FileName);
        });
        crm.MapGet("/quotations/{id:guid}/history", async (Guid id, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.GetQuotationHistoryAsync(ctx.RequireTenant(), id, ct));
        });
        crm.MapGet("/quotations/{id:guid}/audit", async (Guid id, HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.GetQuotationAuditAsync(ctx.RequireTenant(), id, ct));
        });
        crm.MapGet("/approvals/pending", async (HttpContext ctx, CrmService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.GetPendingApprovalsAsync(ctx.RequireTenant(), ct));
        });

        // Director dashboard
        crm.MapGet("/dashboard/director", async (HttpContext ctx, CrmService svc, string? month, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.GetDirectorDashboardAsync(ctx.RequireTenant(), month, ct));
        });
        crm.MapGet("/dashboard/director/drill", async (HttpContext ctx, CrmService svc, string? metric, string? month, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.GetDirectorDrillAsync(ctx.RequireTenant(), metric, month, ct));
        });
    }
}
