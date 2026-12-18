using System.Text;
using Erp.Application;
using Erp.Domain.Entities;
using Erp.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;

namespace Erp.Api;

public static class EndpointsOps
{
    public static void MapOps(this WebApplication app)
    {
        // Communication
        var comm = app.MapGroup("/api/app");
        comm.MapGet("/email/providers", async (HttpContext ctx, EmailQueueAdminService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.EmailProviderManage);
            return Results.Ok(await svc.ListProvidersAsync(ctx.RequireTenant(), ct));
        });
        comm.MapPost("/email/providers", async (ProviderRequest req, HttpContext ctx, EmailQueueAdminService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.EmailProviderManage);
            var config = await svc.SaveProviderAsync(ctx.RequireTenant(), req.Host, req.Port, req.UseTls, req.Username, req.FromAddress, req.FromName, req.ReplyTo, req.SecretReferenceId, req.MaxPerCycle, tc.UserId, ct);
            return Results.Ok(new { config.Id, config.Host, config.Port, config.UseTls, config.FromAddress, config.SecretReferenceId, config.MaxPerCycle, config.IsActive });
        });
        comm.MapPut("/email/providers/{id:guid}", async (Guid id, ProviderRequest req, HttpContext ctx, EmailQueueAdminService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.EmailProviderManage);
            var config = await svc.UpdateProviderAsync(ctx.RequireTenant(), id, req.Host, req.Port, req.UseTls, req.Username, req.FromAddress, req.FromName, req.ReplyTo, req.SecretReferenceId, req.MaxPerCycle, req.IsActive, tc.UserId, ct);
            return Results.Ok(new { config.Id, config.Host, config.Port, config.UseTls, config.FromAddress, config.SecretReferenceId, config.MaxPerCycle, config.IsActive });
        });
        comm.MapDelete("/email/providers/{id:guid}", async (Guid id, HttpContext ctx, EmailQueueAdminService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.EmailProviderManage);
            await svc.DeleteProviderAsync(ctx.RequireTenant(), id, tc.UserId, ct);
            return Results.Ok(new { deleted = true, id });
        });
        comm.MapPost("/email/test", async (TestEmailRequest req, HttpContext ctx, ICommunicationService commSvc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.EmailQueueManage);
            return await ctx.WithIdempotencyAsync(async () =>
            {
                var locale = string.IsNullOrWhiteSpace(req.Locale) ? await ctx.ResolveLocaleAsync(ctx.RequireTenant(), tc.UserId, ct) : req.Locale!;
                var msg = await commSvc.EnqueueTestAsync(ctx.RequireTenant(), req.ToAddress, locale, tc.UserId, ct);
                return (200, (object)new { messageId = msg.Id, status = msg.Status, queued = true });
            });
        });
        comm.MapPost("/communications/enqueue", async (EmailQueueEnqueueRequest req, HttpContext ctx, ICommunicationService commSvc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.EmailQueueManage);
            var tenantId = ctx.RequireTenant();
            var resolvedLocale = string.IsNullOrWhiteSpace(req.Locale) ? await ctx.ResolveLocaleAsync(tenantId, tc.UserId, ct) : new LocaleFormatter().ResolveLocale(req.Locale, null, null);
            if (!string.IsNullOrWhiteSpace(req.TemplateKey))
            {
                var templated = await commSvc.EnqueueLocalizedAsync(tenantId, req.ToAddress, req.ToDisplayName, resolvedLocale, req.TemplateKey!, req.TemplateData ?? new Dictionary<string, string>(), req.IdempotencyKey ?? "tpl-" + Guid.NewGuid().ToString("N"), tc.UserId, req.Priority, req.ScheduledForUtc, maxAttempts: req.MaxAttempts ?? 5, ct: ct);
                return Results.Ok(new { messageId = templated.Id, status = templated.Status, queued = true, templateKey = templated.TemplateKey, templateVersion = templated.TemplateVersion });
            }
            var provider = await ctx.RequestServices.GetRequiredService<IEmailProviderConfigurationRepository>().GetActiveDefaultAsync(tenantId, ct);
            var defaultFrom = ctx.RequestServices.GetRequiredService<IEmailQueueOptions>().DefaultFromAddress;
            var msg = await commSvc.EnqueueAsync(new EmailEnqueueRequest(tenantId, req.ToAddress, req.ToDisplayName, null, null, provider?.FromAddress ?? defaultFrom, provider?.FromName, provider?.ReplyTo, req.Subject, req.HtmlBody, req.TextBody, "Custom", resolvedLocale, 1, null, provider?.Id, Statuses.EmailQueued, req.Priority, req.ScheduledForUtc, req.MaxAttempts ?? 5, req.IdempotencyKey, Guid.NewGuid().ToString("N"), tc.UserId), ct);
            return Results.Ok(new { messageId = msg.Id, status = msg.Status, queued = true });
        });
        comm.MapGet("/email-queue", async (HttpContext ctx, EmailQueueAdminService svc, string? status, string? recipient = null, int page = 1, int pageSize = 20, CancellationToken ct = default) =>
        {
            await ctx.RequirePermissionAsync(Permissions.EmailQueueRead);
            var tenantId = ctx.RequireTenant();
            var list = string.IsNullOrWhiteSpace(recipient) ? await svc.ListQueueAsync(tenantId, status, page, pageSize, ct) : await svc.ListQueueFilteredAsync(tenantId, status, recipient, page, pageSize, ct);
            var totalCount = string.IsNullOrWhiteSpace(recipient) ? await svc.CountQueueAsync(tenantId, status, ct) : await svc.CountQueueFilteredAsync(tenantId, status, recipient, ct);
            return Results.Ok(new { items = list.Select(m => new { m.Id, m.TenantId, m.ToAddress, m.Subject, m.Status, m.Priority, m.TemplateKey, m.Locale, m.AttemptCount, m.MaxAttempts, m.ScheduledForUtc, m.AvailableAtUtc, m.CreatedAtUtc, m.SentAtUtc, m.IdempotencyKey }), page, pageSize, totalCount });
        });
        comm.MapGet("/email-queue/{id:guid}", async (Guid id, HttpContext ctx, EmailQueueAdminService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.EmailQueueRead);
            return Results.Ok(await svc.InspectAsync(ctx.RequireTenant(), id, ct));
        });
        comm.MapGet("/email-queue/{id:guid}/attempts", async (Guid id, HttpContext ctx, EmailQueueAdminService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.EmailQueueRead);
            return Results.Ok(await svc.ListAttemptsAsync(ctx.RequireTenant(), id, ct));
        });
        comm.MapPost("/email-queue/{id:guid}/cancel", async (Guid id, HttpContext ctx, EmailQueueAdminService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.EmailQueueManage);
            var m = await svc.CancelAsync(ctx.RequireTenant(), id, tc.UserId, ct);
            return Results.Ok(new { m.Id, m.Status });
        });
        comm.MapPost("/email-queue/{id:guid}/retry", async (Guid id, HttpContext ctx, EmailQueueAdminService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.EmailQueueManage);
            var m = await svc.RetryAsync(ctx.RequireTenant(), id, tc.UserId, ct);
            return Results.Ok(new { m.Id, m.Status });
        });
        comm.MapGet("/email-queue/suppressions", async (HttpContext ctx, EmailQueueAdminService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.EmailQueueRead);
            return Results.Ok(await svc.ListSuppressionsAsync(ctx.RequireTenant(), ct));
        });
        comm.MapPost("/email-queue/suppressions", async (SuppressionRequest req, HttpContext ctx, EmailQueueAdminService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.EmailQueueManage);
            return Results.Ok(await svc.AddSuppressionAsync(ctx.RequireTenant(), req.Email, req.Reason ?? "Manual", tc.UserId, ct));
        });
        comm.MapDelete("/email-queue/suppressions/{id:guid}", async (Guid id, HttpContext ctx, EmailQueueAdminService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.EmailQueueManage);
            await svc.RemoveSuppressionAsync(ctx.RequireTenant(), id, tc.UserId, ct);
            return Results.Ok(new { deleted = true, id });
        });
        comm.MapGet("/communications/templates", async (HttpContext ctx, LocalizationService svc, string? templateKey, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.LocalizationRead);
            return Results.Ok(await svc.ListTemplatesAsync(ctx.RequireTenant(), templateKey, ct));
        });
        comm.MapPost("/communications/templates", async (TemplateRequest req, HttpContext ctx, LocalizationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.LocalizationManage);
            var t = await svc.SaveTemplateAsync(ctx.RequireTenant(), req.Module ?? "Core", req.TemplateKey, req.Locale, req.Subject, req.Html, req.Text, tc.UserId, ct);
            return Results.Ok(t);
        });
        comm.MapPost("/communications/templates/{id:guid}/publish", async (Guid id, HttpContext ctx, LocalizationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.LocalizationManage);
            return Results.Ok(await svc.PublishTemplateAsync(ctx.RequireTenant(), id, tc.UserId, ct));
        });

        // Localization
        var loc = app.MapGroup("/api/app/localization");
        loc.MapGet("/resources", async (HttpContext ctx, LocalizationService svc, string? module, string? locale, int page = 1, int pageSize = 20, CancellationToken ct = default) =>
        {
            await ctx.RequirePermissionAsync(Permissions.LocalizationRead);
            var tenantId = ctx.RequireTenant();
            var resources = await svc.ListResourcesAsync(module, locale, tenantId, ct);
            if (PagingQuery.WantsPaging(ctx))
            {
                page = Math.Max(1, page);
                pageSize = Math.Clamp(pageSize, 1, 200);
                var total = resources.Count;
                var items = resources.Skip((page - 1) * pageSize).Take(pageSize).ToList();
                return Results.Ok(new { items, page, pageSize, totalCount = total, totalPages = (int)Math.Ceiling(total / (double)pageSize) });
            }
            return Results.Ok(resources);
        });
        loc.MapPost("/resources", async (LocalizationResourceRequest req, HttpContext ctx, LocalizationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.LocalizationManage);
            var r = await svc.SaveResourceAsync(ctx.RequireTenant(), req.Module ?? "Core", req.Key, req.Locale, req.Text, tc.UserId, req.Version, ct);
            return Results.Ok(r);
        });
        loc.MapPost("/resources/{id:guid}/publish", async (Guid id, HttpContext ctx, LocalizationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.LocalizationManage);
            return Results.Ok(await svc.PublishResourceAsync(ctx.RequireTenant(), id, tc.UserId, ct));
        });
        loc.MapPost("/resources/{id:guid}/retire", async (Guid id, HttpContext ctx, LocalizationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.LocalizationManage);
            return Results.Ok(await svc.RetireResourceAsync(ctx.RequireTenant(), id, tc.UserId, ct));
        });
        loc.MapGet("/resolve", async (string key, string? module, string? locale, HttpContext ctx, ILocalizationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            var tenantId = ctx.RequireTenant();
            var localization = ctx.RequestServices.GetRequiredService<ILocalizationService>();
            var resolvedLocale = await localization.ResolveLocaleAsync(tenantId, tc.UserId,
                !string.IsNullOrWhiteSpace(locale) ? locale : ctx.Request.Headers["X-Locale"].ToString(),
                ctx.Request.Headers["Accept-Language"].ToString(), ct);
            var text = await svc.GetTextAsync(tenantId, module ?? "Core", key, resolvedLocale, null, null, ct);
            return Results.Ok(new { key, module = module ?? "Core", text, locale = resolvedLocale });
        });
        loc.MapGet("/check", async (HttpContext ctx, ILocalizationService svc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            var complete = await svc.CheckCompletenessAsync(ct);
            return Results.Ok(new { complete });
        });
        loc.MapPost("/pdf", async (PdfRenderRequest req, HttpContext ctx, IPdfRenderer pdf, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            var bytes = pdf.RenderTextPdf(req.Title, req.Body, req.Locale);
            return Results.File(bytes, "application/pdf", "document.pdf");
        });
        loc.MapPost("/phone/normalize", async (PhoneNormalizeRequest req, HttpContext ctx) =>
        {
            await ctx.RequireAuthAsync();
            var normalized = BangladeshPhone.Normalize(req.Phone);
            if (normalized is null)
                throw new ErpException(422, ErrorCodes.ValidationFailed, "Invalid Bangladesh mobile phone number.", new { field = "phone", input = req.Phone }, preserveMessage: true);
            return Results.Ok(new { valid = true, input = req.Phone, normalized, localFormat = BangladeshPhone.ToLocal(normalized) });
        });

        // Legal
        var legal = app.MapGroup("/api/app/legal");
        legal.MapGet("/rule-sets", async (HttpContext ctx, LegalService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.LegalRead);
            return Results.Ok(await svc.ListRuleSetsAsync(ctx.RequireTenant(), ct));
        });
        legal.MapPost("/rule-sets", async (LegalRuleSetRequest req, HttpContext ctx, LegalService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.LegalManage);
            return Results.Ok(await svc.CreateRuleSetAsync(ctx.RequireTenant(), req.Code, req.Jurisdiction ?? "BD", req.LegalSourceTitle, req.Name, tc.UserId, ct));
        });
        legal.MapGet("/rule-sets/{id:guid}/versions", async (Guid id, HttpContext ctx, LegalService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.LegalRead);
            return Results.Ok(await svc.ListVersionsAsync(id, ctx.RequireTenant(), ct));
        });
        legal.MapPost("/rule-sets/{id:guid}/versions", async (Guid id, LegalVersionRequest req, HttpContext ctx, LegalService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.LegalManage);
            return Results.Ok(await svc.CreateVersionAsync(ctx.RequireTenant(), id, req.Version, req.EffectiveFrom, req.EffectiveTo, req.ParametersJson, req.LabelsJson, req.Status, tc.UserId, ct));
        });
        legal.MapPost("/rule-versions/{id:guid}/approve", async (Guid id, ApproveRequest req, HttpContext ctx, LegalService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.LegalManage);
            return Results.Ok(await svc.ApproveVersionAsync(ctx.RequireTenant(), id, req.LegalReviewReference, tc.UserId, ct));
        });
        legal.MapPost("/rule-versions/{id:guid}/retire", async (Guid id, HttpContext ctx, LegalService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.LegalManage);
            return Results.Ok(await svc.RetireVersionAsync(ctx.RequireTenant(), id, tc.UserId, ct));
        });
        legal.MapGet("/rules/resolve", async (string key, DateOnly asOf, HttpContext ctx, LegalService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.LegalRead);
            return Results.Ok(await svc.ResolveRuleAsync(key, asOf, ctx.RequireTenant(), ct));
        });
        legal.MapPost("/tenant-policy/validate", async (TenantPolicyCheckRequest req, HttpContext ctx, LegalService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.ConfigManage);
            var result = await svc.ValidateTenantPolicyAsync(ctx.RequireTenant(), req.RuleKey, req.Value, req.AsOfDate ?? DateOnly.FromDateTime(DateTime.UtcNow), ct);
            if (!result.Allowed)
                throw new ErpException(422, result.Code, result.Message, new { result.Allowed, result.Code, result.RuleKey, result.Version, result.RequiredMinimum });
            return Results.Ok(result);
        });
        legal.MapGet("/calendars", async (HttpContext ctx, LegalService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.LegalRead);
            return Results.Ok(await svc.ListCalendarsAsync(ctx.RequireTenant(), ct));
        });
        legal.MapPost("/calendars", async (CalendarRequest req, HttpContext ctx, LegalService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.LegalManage);
            var calendar = await svc.CreateCalendarAsync(ctx.RequireTenant(), req.Version, req.EffectiveFrom, req.EffectiveTo, req.Holidays.Select(h => (h.Date, h.NameBn, h.NameEn, h.Type, h.IsRestDay)), req.LegalReviewReference, tc.UserId, ct);
            return Results.Ok(calendar);
        });
        legal.MapPost("/calendars/{id:guid}/approve", async (Guid id, ApproveRequest req, HttpContext ctx, LegalService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.LegalManage);
            return Results.Ok(await svc.ApproveCalendarAsync(ctx.RequireTenant(), id, req.LegalReviewReference, tc.UserId, ct));
        });
        legal.MapGet("/calendars/{id:guid}/holidays", async (Guid id, HttpContext ctx, LegalService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.LegalRead);
            var holidays = await svc.ListHolidaysAsync(id, ct);
            return Results.Ok(holidays.Select(h => new { h.Id, h.StatutoryCalendarId, h.Date, h.NameBn, h.NameEn, h.Type, h.IsRestDay }));
        });
        legal.MapGet("/calendars/resolve", async (DateOnly asOf, string? locale, HttpContext ctx, LegalService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.LegalRead);
            return Results.Ok(await svc.ResolveCalendarAsync(ctx.RequireTenant(), asOf, locale, ct));
        });
        legal.MapGet("/templates", async (HttpContext ctx, LegalService svc, string? templateKey, string? locale, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.LegalRead);
            return Results.Ok(await svc.ListStatutoryTemplatesAsync(ctx.RequireTenant(), templateKey, locale, ct));
        });
        legal.MapPost("/templates", async (StatutoryTemplateRequest req, HttpContext ctx, LegalService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.LegalManage);
            return Results.Ok(await svc.CreateStatutoryTemplateAsync(ctx.RequireTenant(), req.TemplateKey, req.Locale, req.Version, req.Title, req.BodyTemplate, req.EffectiveFrom, req.EffectiveTo, tc.UserId, ct));
        });
        legal.MapPost("/templates/{id:guid}/approve", async (Guid id, ApproveRequest req, HttpContext ctx, LegalService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.LegalManage);
            return Results.Ok(await svc.ApproveStatutoryTemplateAsync(ctx.RequireTenant(), id, req.LegalReviewReference, tc.UserId, ct));
        });
        legal.MapPost("/templates/render", async (RenderTemplateRequest req, HttpContext ctx, LegalService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.LegalRead);
            var text = await svc.RenderStatutoryTemplateAsync(ctx.RequireTenant(), req.TemplateKey, req.Locale, req.AsOfDate, req.Data ?? new Dictionary<string, string>(), ct);
            return Results.Ok(new { rendered = text });
        });
        legal.MapGet("/signoffs", async (HttpContext ctx, LegalService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.LegalRead);
            return Results.Ok(await svc.ListSignoffsAsync(ctx.RequireTenant(), ct));
        });
        legal.MapPost("/signoffs", async (SignoffRequest req, HttpContext ctx, LegalService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.LegalManage);
            return Results.Ok(await svc.AddSignoffAsync(ctx.RequireTenant(), req.RuleVersionId, req.StatutoryCalendarId, req.ReviewerName, req.ReviewerOrganization, req.SignoffReference, req.Scope, tc.UserId, ct));
        });

        // Audit
        var audit = app.MapGroup("/api/app/audit");
        audit.MapGet("", async (HttpContext ctx, IAuditService svc, int limit = 200, int page = 1, int pageSize = 20, string? action = null, Guid? actorUserId = null, DateTime? fromUtc = null, DateTime? toUtc = null, string? outcome = null, string? search = null, CancellationToken ct = default) =>
        {
            await ctx.RequirePermissionAsync(Permissions.AuditRead);
            var tenantId = ctx.RequireTenant();
            if (PagingQuery.WantsPaging(ctx))
                return Results.Ok(await svc.ListPagedAsync(tenantId, page, pageSize, action, actorUserId, fromUtc, toUtc, outcome, search, ct));
            return Results.Ok(await svc.ListAsync(tenantId, Math.Clamp(limit, 1, 1000), ct: ct));
        });
        audit.MapGet("/verify", async (HttpContext ctx, IAuditService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.AuditRead);
            return Results.Ok(await svc.VerifyChainAsync(ctx.RequireTenant(), ct));
        });

        // Workflow
        var wf = app.MapGroup("/api/app/workflow");
        wf.MapGet("/definitions", async (HttpContext ctx, WorkflowService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.WorkflowRead);
            return Results.Ok(await svc.ListDefinitionsAsync(ctx.RequireTenant(), ct));
        });
        wf.MapPost("/definitions", async (WorkflowDefinitionRequest req, HttpContext ctx, WorkflowService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.WorkflowManage);
            return Results.Ok(await svc.CreateDefinitionAsync(ctx.RequireTenant(), req.Code, req.Name, req.StepsJson, req.ConditionsJson, req.Version, tc.UserId, ct));
        });
        wf.MapPost("/instances", async (WorkflowSubmitRequest req, HttpContext ctx, WorkflowService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.WorkflowManage);
            return Results.Ok(await svc.SubmitAsync(ctx.RequireTenant(), req.Code, req.EntityType, req.EntityId, req.Amount, req.Currency ?? "BDT", tc.UserId!.Value, ct));
        });
        wf.MapGet("/instances", async (HttpContext ctx, WorkflowService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.WorkflowRead);
            return Results.Ok(await svc.ListInstancesAsync(ctx.RequireTenant(), ct));
        });
        wf.MapGet("/instances/{id:guid}", async (Guid id, HttpContext ctx, WorkflowService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.WorkflowRead);
            var inst = await svc.GetInstanceAsync(ctx.RequireTenant(), id, ct);
            return Results.Ok(new { instance = inst, transitions = await svc.ListTransitionsAsync(id, ct) });
        });
        wf.MapPost("/instances/{id:guid}/approve", async (Guid id, WorkflowDecisionRequest? req, HttpContext ctx, WorkflowService svc, ITenantContext tc, CancellationToken ct) =>
        {
            var tenantId = ctx.RequireTenant();
            await ctx.RequirePermissionAsync(Permissions.WorkflowManage);
            var instance = await svc.GetInstanceAsync(tenantId, id, ct);
            await ctx.RequirePermissionAsync(Permissions.WorkflowManage, amount: instance.Amount);
            return Results.Ok(await svc.ApproveAsync(tenantId, id, tc.UserId!.Value, req?.Comment, ct));
        });
        wf.MapPost("/instances/{id:guid}/reject", async (Guid id, WorkflowDecisionRequest req, HttpContext ctx, WorkflowService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.WorkflowManage);
            return Results.Ok(await svc.RejectAsync(ctx.RequireTenant(), id, tc.UserId!.Value, req.Comment, ct));
        });
        wf.MapPost("/instances/{id:guid}/resubmit", async (Guid id, HttpContext ctx, WorkflowService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.WorkflowManage);
            return Results.Ok(await svc.ResubmitAsync(ctx.RequireTenant(), id, tc.UserId!.Value, ct));
        });
        wf.MapPost("/instances/{id:guid}/cancel", async (Guid id, HttpContext ctx, WorkflowService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.WorkflowManage);
            return Results.Ok(await svc.CancelAsync(ctx.RequireTenant(), id, tc.UserId!.Value, ct));
        });
        wf.MapPost("/simulate", async (WorkflowSimulateRequest req, HttpContext ctx, WorkflowService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.WorkflowRead);
            return Results.Ok(await svc.SimulateAsync(ctx.RequireTenant(), req.Code, req.Amount, ct));
        });

        // Documents
        var docs = app.MapGroup("/api/app/documents");
        docs.MapGet("", async (HttpContext ctx, DocumentService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.DocumentsRead, resourceType: "Document");
            return Results.Ok(await svc.ListAsync(ctx.RequireTenant(), ct));
        });
        docs.MapPost("", async (HttpContext ctx, DocumentService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.DocumentsManage, resourceType: "Document");
            if (!ctx.Request.HasFormContentType) throw new ErpException(422, ErrorCodes.ValidationFailed, "Multipart form data required.");
            var form = await ctx.Request.ReadFormAsync(ct);
            var file = form.Files.FirstOrDefault() ?? throw new ErpException(422, ErrorCodes.ValidationFailed, "File is required.");
            using var ms = new MemoryStream(); await file.CopyToAsync(ms, ct);
            Guid? previous = Guid.TryParse(form["previousVersionId"].FirstOrDefault(), out var pg) ? pg : null;
            var doc = await svc.UploadAsync(ctx.RequireTenant(), file.FileName, file.ContentType, ms.ToArray(), form["category"].FirstOrDefault() ?? "General", previous, form["relatedResourceType"].FirstOrDefault(), form["relatedResourceId"].FirstOrDefault(), tc.UserId, ct);
            return Results.Created($"/api/app/documents/{doc.Id}", doc);
        });
        docs.MapGet("/{id:guid}/download", async (Guid id, HttpContext ctx, DocumentService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.DocumentsRead, resourceType: "Document", resourceId: id.ToString());
            var d = await svc.DownloadAsync(ctx.RequireTenant(), id, tc.UserId, ct);
            return Results.File(d.Content, d.ContentType, d.FileName);
        });
        docs.MapGet("/{id:guid}/versions", async (Guid id, HttpContext ctx, DocumentService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.DocumentsRead, resourceType: "Document", resourceId: id.ToString());
            return Results.Ok(await svc.ListVersionsAsync(ctx.RequireTenant(), id, ct));
        });
        docs.MapPost("/{id:guid}/legal-hold", async (Guid id, LegalHoldRequest req, HttpContext ctx, DocumentService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.DocumentsManage, resourceType: "Document", resourceId: id.ToString());
            return Results.Ok(await svc.SetLegalHoldAsync(ctx.RequireTenant(), id, req.Hold, tc.UserId, ct));
        });
        docs.MapDelete("/{id:guid}", async (Guid id, HttpContext ctx, DocumentService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.DocumentsManage, resourceType: "Document", resourceId: id.ToString());
            await svc.DeleteAsync(ctx.RequireTenant(), id, tc.UserId, ct);
            return Results.Ok(new { deleted = true });
        });

        // Numbering / Jobs
        var num = app.MapGroup("/api/app/numbering");
        num.MapGet("/sequences", async (HttpContext ctx, NumberSequenceService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.NumberingManage);
            return Results.Ok(await svc.ListAsync(ctx.RequireTenant(), ct));
        });
        num.MapPost("/sequences", async (SequenceRequest req, HttpContext ctx, NumberSequenceService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.NumberingManage);
            return Results.Ok(await svc.CreateAsync(ctx.RequireTenant(), req.Module, req.DocumentType, req.BranchReference ?? "", req.FinancialYear ?? "", req.Prefix ?? "", req.Padding ?? 4, req.GapPolicy, req.StatutoryHookKey, tc.UserId, ct));
        });
        num.MapPost("/sequences/{id:guid}/allocate", async (Guid id, HttpContext ctx, NumberSequenceService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.NumberingManage);
            var number = await svc.AllocateAsync(ctx.RequireTenant(), id, tc.UserId, ct);
            return Results.Ok(new { number });
        });
        num.MapGet("/sequences/{id:guid}/allocations", async (Guid id, HttpContext ctx, NumberSequenceService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.NumberingManage);
            return Results.Ok(await svc.ListAllocationsAsync(ctx.RequireTenant(), id, ct));
        });
        num.MapPost("/sequences/{id:guid}/allocations/{allocationId:guid}/void", async (Guid id, Guid allocationId, VoidAllocationRequest? req, HttpContext ctx, NumberSequenceService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.NumberingManage);
            return Results.Ok(await svc.VoidAllocationAsync(ctx.RequireTenant(), id, allocationId, req?.Reason, tc.UserId, ct));
        });

        var jobs = app.MapGroup("/api/app/jobs");
        jobs.MapGet("", async (HttpContext ctx, JobService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.JobsManage);
            return Results.Ok(await svc.ListAsync(ctx.RequireTenant(), ct));
        });
        jobs.MapPost("", async (JobRequest req, HttpContext ctx, JobService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.JobsManage);
            return Results.Ok(await svc.CreateAsync(ctx.RequireTenant(), req.Name, req.JobType, req.Cron, req.NextRunUtc, req.TimeZone ?? "Asia/Dhaka", req.Recurring, req.IdempotencyKey, tc.UserId, ct));
        });
        jobs.MapPost("/{id:guid}/cancel", async (Guid id, HttpContext ctx, JobService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.JobsManage);
            return Results.Ok(await svc.CancelAsync(ctx.RequireTenant(), id, tc.UserId, ct));
        });
        jobs.MapPost("/{id:guid}/execute", async (Guid id, bool? transientFailure, HttpContext ctx, JobService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.JobsManage);
            return Results.Ok(await svc.ExecuteAsync(ctx.RequireTenant(), id, transientFailure ?? false, ct));
        });
        jobs.MapGet("/{id:guid}/executions", async (Guid id, HttpContext ctx, JobService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.JobsManage);
            return Results.Ok(await svc.ListExecutionsAsync(ctx.RequireTenant(), id, ct));
        });

        // Integrations / entitlements / search / notifications
        var intg = app.MapGroup("/api/app");
        intg.MapGet("/api-clients", async (HttpContext ctx, IntegrationService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.IntegrationsManage);
            var list = await svc.ListApiClientsAsync(ctx.RequireTenant(), ct);
            return Results.Ok(list.Select(c => new { c.Id, c.ClientId, c.Name, c.ScopesCsv, c.IsActive, c.LastUsedAtUtc, c.CreatedAtUtc }));
        });
        intg.MapPost("/api-clients", async (ApiClientRequest req, HttpContext ctx, IntegrationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.IntegrationsManage);
            var created = await svc.CreateApiClientAsync(ctx.RequireTenant(), req.Name, req.Scopes, tc.UserId, ct);
            return Results.Ok(new { id = created.Client.Id, clientId = created.Client.ClientId, name = created.Client.Name, scopes = created.Client.ScopesCsv, secret = created.RawSecret });
        });
        intg.MapPost("/api-clients/{id:guid}/rotate", async (Guid id, HttpContext ctx, IntegrationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.IntegrationsManage);
            var created = await svc.RotateApiClientSecretAsync(ctx.RequireTenant(), id, tc.UserId, ct);
            return Results.Ok(new { clientId = created.Client.ClientId, secret = created.RawSecret });
        });
        intg.MapPost("/api-clients/{id:guid}/revoke", async (Guid id, HttpContext ctx, IntegrationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.IntegrationsManage);
            var client = await svc.RevokeApiClientAsync(ctx.RequireTenant(), id, tc.UserId, ct);
            return Results.Ok(new { client.Id, client.ClientId, client.IsActive, client.RevokedAtUtc });
        });
        intg.MapPost("/api-clients/authenticate", async (ApiClientAuthRequest req, IntegrationService svc, CancellationToken ct) =>
        {
            var ok = await svc.AuthenticateApiClientAsync(req.ClientId, req.ClientSecret, req.RequiredScope, ct);
            if (!ok) throw new ErpException(401, ErrorCodes.Unauthenticated, "Invalid API client credentials.", null, preserveMessage: true);
            return Results.Ok(new { authenticated = true, clientId = req.ClientId, scope = req.RequiredScope });
        });
        intg.MapGet("/webhook-subscriptions", async (HttpContext ctx, IntegrationService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.IntegrationsManage);
            return Results.Ok(await svc.ListWebhookSubscriptionsAsync(ctx.RequireTenant(), ct));
        });
        intg.MapPost("/webhook-subscriptions", async (WebhookSubscriptionRequest req, HttpContext ctx, IntegrationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.IntegrationsManage);
            return Results.Ok(await svc.CreateWebhookSubscriptionAsync(ctx.RequireTenant(), req.EventTypes, req.TargetUrl, req.SecretReferenceId, tc.UserId, ct));
        });
        intg.MapGet("/webhook-subscriptions/{id:guid}/deliveries", async (Guid id, HttpContext ctx, IntegrationService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.IntegrationsManage);
            return Results.Ok(await svc.ListWebhookDeliveriesAsync(ctx.RequireTenant(), id, ct));
        });
        intg.MapPost("/webhook-subscriptions/{id:guid}/deliveries", async (Guid id, WebhookDeliveryRequest req, HttpContext ctx, IntegrationService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.IntegrationsManage);
            return Results.Ok(await svc.EnqueueWebhookDeliveryAsync(ctx.RequireTenant(), id, req.EventType, req.Payload, ct));
        });
        intg.MapGet("/entitlements", async (HttpContext ctx, IntegrationService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.EntitlementsManage);
            return Results.Ok(await svc.ListEntitlementsAsync(ctx.RequireTenant(), ct));
        });
        intg.MapPut("/entitlements", async (EntitlementRequest req, HttpContext ctx, IntegrationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.EntitlementsManage);
            return Results.Ok(await svc.SetEntitlementAsync(ctx.RequireTenant(), req.FeatureKey, req.IsEnabled, req.Limit, req.Source, req.ExpiresAtUtc, tc.UserId, ct));
        });
        intg.MapGet("/search", async (HttpContext ctx, IntegrationService svc, IAuthorizationService authz, string? q, int limit = 20, CancellationToken ct = default) =>
        {
            await ctx.RequireAuthAsync();
            if (string.IsNullOrWhiteSpace(q)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Search query is required.");
            var tenantId = ctx.RequireTenant();
            var tc = ctx.RequestServices.GetRequiredService<ITenantContext>();
            var types = new List<string>();
            if (await authz.HasPermissionAsync(tenantId, tc.UserId, tc.MembershipId, Permissions.UsersRead, ct)) types.Add("User");
            if (await authz.HasPermissionAsync(tenantId, tc.UserId, tc.MembershipId, Permissions.OrganizationRead, ct)) types.Add("OrganizationUnit");
            if (await authz.HasPermissionAsync(tenantId, tc.UserId, tc.MembershipId, Permissions.DocumentsRead, ct)) types.Add("Document");
            if (await authz.HasPermissionAsync(tenantId, tc.UserId, tc.MembershipId, Permissions.LegalRead, ct)) types.Add("LegalRule");
            if (types.Count == 0) throw new ErpException(403, ErrorCodes.PermissionDenied, "No search permissions.");
            return Results.Ok(await svc.SearchAsync(tenantId, q!, limit, types, ct));
        });
        intg.MapGet("/notifications", async (HttpContext ctx, IntegrationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.ListNotificationsAsync(ctx.RequireTenant(), tc.UserId!.Value, ct));
        });
        intg.MapPost("/notifications", async (NotificationRequest req, HttpContext ctx, IntegrationService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.UsersManage);
            return Results.Ok(await svc.CreateNotificationAsync(ctx.RequireTenant(), req.RecipientUserId, req.TemplateKey, req.Title, req.Body, req.Locale ?? "bn-BD", req.LinkUrl, ct));
        });
        intg.MapPost("/notifications/{id:guid}/read", async (Guid id, HttpContext ctx, IntegrationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.UpdateNotificationStatusAsync(ctx.RequireTenant(), tc.UserId!.Value, id, "read", ct));
        });
        intg.MapPost("/notifications/{id:guid}/archive", async (Guid id, HttpContext ctx, IntegrationService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.UpdateNotificationStatusAsync(ctx.RequireTenant(), tc.UserId!.Value, id, "archive", ct));
        });

        // Modules
        var modules = app.MapGroup("/api/app/modules");
        modules.MapGet("", async (HttpContext ctx, IModuleRegistry registry, ITenantContext tc, int page = 1, int pageSize = 20, CancellationToken ct = default) =>
        {
            await ctx.RequireAuthAsync();
            var tenantId = tc.TenantId;
            if (PagingQuery.WantsPaging(ctx))
            {
                var paged = await registry.ListPagedAsync(page, pageSize, ct);
                var items = new List<object>();
                foreach (var m in paged.Items)
                {
                    var effective = tenantId.HasValue ? await registry.IsModuleEnabledAsync(tenantId.Value, m.ModuleId, ct) : m.IsEnabledByDefault;
                    items.Add(new { m.ModuleId, m.DisplayName, m.Version, m.CoreCompatibilityRange, m.IsEnabledByDefault, isGlobalEnabled = m.IsEnabledByDefault, isEnabled = effective });
                }
                return Results.Ok(new PagedResult<object>(items, paged.Page, paged.PageSize, paged.TotalCount));
            }
            var list = await registry.ListAsync(ct);
            var result = new List<object>();
            foreach (var m in list)
            {
                var effective = tenantId.HasValue ? await registry.IsModuleEnabledAsync(tenantId.Value, m.ModuleId, ct) : m.IsEnabledByDefault;
                result.Add(new { m.ModuleId, m.DisplayName, m.Version, m.CoreCompatibilityRange, m.IsEnabledByDefault, isGlobalEnabled = m.IsEnabledByDefault, isEnabled = effective });
            }
            return Results.Ok(result);
        });
        modules.MapPost("/register", async (ModuleManifestRequest req, HttpContext ctx, IModuleRegistry registry, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync("platform.modules.manage");
            return Results.Ok(await registry.RegisterAsync(req.Manifest, ct));
        });
        modules.MapPost("/{moduleId}/enable", async (string moduleId, HttpContext ctx, IModuleRegistry registry, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.ModulesManage);
            await registry.SetTenantModuleAsync(ctx.RequireTenant(), moduleId, true, ct);
            return Results.Ok(new { moduleId, enabled = true });
        });
        modules.MapPost("/{moduleId}/disable", async (string moduleId, HttpContext ctx, IModuleRegistry registry, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.ModulesManage);
            await registry.SetTenantModuleAsync(ctx.RequireTenant(), moduleId, false, ct);
            return Results.Ok(new { moduleId, enabled = false });
        });
        modules.MapPost("/{moduleId}/global-enable", async (string moduleId, HttpContext ctx, IModuleRegistry registry, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync("platform.modules.manage");
            var reg = await registry.SetGlobalModuleEnabledAsync(moduleId, true, ct);
            return Results.Ok(new { moduleId = reg.ModuleId, enabled = true });
        });
        modules.MapPost("/{moduleId}/global-disable", async (string moduleId, HttpContext ctx, IModuleRegistry registry, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync("platform.modules.manage");
            var reg = await registry.SetGlobalModuleEnabledAsync(moduleId, false, ct);
            return Results.Ok(new { moduleId = reg.ModuleId, enabled = false });
        });
        modules.MapGet("/{moduleId}/enabled", async (string moduleId, HttpContext ctx, IModuleRegistry registry, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(new { moduleId, enabled = await registry.IsModuleEnabledAsync(ctx.RequireTenant(), moduleId, ct) });
        });

        // Bulk import/export
        var bulk = app.MapGroup("/api/app");
        bulk.MapGet("/imports", async (HttpContext ctx, IBulkImportFramework framework, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.ImportsManage);
            var batches = await framework.ListBatchesAsync(ctx.RequireTenant(), ct);
            return Results.Ok(batches.Select(b => new { b.Id, b.ImportType, b.FileName, b.Mode, b.IsDryRun, b.Status, b.TotalRows, b.ValidRows, b.ErrorRows, b.CommittedRows, b.CreatedAtUtc, b.CompletedAtUtc }));
        });
        bulk.MapGet("/imports/templates/{importType}", async (string importType, string? format, string? locale, HttpContext ctx, IBulkImportFramework framework, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.ImportsManage);
            var resolvedLocale = string.IsNullOrWhiteSpace(locale) ? await ctx.ResolveLocaleAsync(ctx.RequireTenant(), ctx.RequestServices.GetRequiredService<ITenantContext>().UserId, ct) : locale!;
            var bytes = await framework.GetTemplateAsync(importType, format ?? "csv", resolvedLocale, ct);
            var ext = string.Equals(format, "xlsx", StringComparison.OrdinalIgnoreCase) ? "xlsx" : "csv";
            return Results.File(bytes, ext == "xlsx" ? "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" : "text/csv", $"template-{importType}.{ext}");
        });
        bulk.MapPost("/imports", async (HttpContext ctx, IBulkImportFramework framework, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.ImportsManage);
            if (!ctx.Request.HasFormContentType) throw new ErpException(422, ErrorCodes.ValidationFailed, "Multipart form data required.");
            var form = await ctx.Request.ReadFormAsync(ct);
            var file = form.Files.FirstOrDefault() ?? throw new ErpException(422, ErrorCodes.ValidationFailed, "File is required.");
            using var ms = new MemoryStream(); await file.CopyToAsync(ms, ct);
            var importType = form["importType"].FirstOrDefault() ?? throw new ErpException(422, ErrorCodes.ValidationFailed, "importType field is required.");
            var mode = form["mode"].FirstOrDefault() ?? "AllOrNothing";
            var dryRun = bool.TryParse(form["dryRun"].FirstOrDefault(), out var dr) && dr;
            var locale = form["locale"].FirstOrDefault();
            if (string.IsNullOrWhiteSpace(locale)) locale = await ctx.ResolveLocaleAsync(ctx.RequireTenant(), tc.UserId, ct);
            var key = ctx.Request.Headers["Idempotency-Key"].FirstOrDefault() ?? form["idempotencyKey"].FirstOrDefault() ?? throw new ErpException(422, ErrorCodes.ValidationFailed, "Idempotency-Key header required.");
            var result = await framework.SubmitAsync(new BulkImportRequest(ctx.RequireTenant(), importType, file.FileName, ms.ToArray(), mode, dryRun, key, locale, tc.UserId, tc.MembershipId), ct);
            return Results.Ok(result);
        });
        bulk.MapGet("/imports/{id:guid}", async (Guid id, HttpContext ctx, IBulkImportFramework framework, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.ImportsManage);
            var batch = await framework.GetStatusAsync(ctx.RequireTenant(), id, ct);
            return Results.Ok(new { batch!.Id, batch.ImportType, batch.FileName, batch.Mode, batch.IsDryRun, batch.Status, batch.TotalRows, batch.ValidRows, batch.ErrorRows, batch.CommittedRows, batch.CreatedAtUtc, batch.CompletedAtUtc });
        });
        bulk.MapGet("/imports/{id:guid}/errors", async (Guid id, string? format, string? locale, HttpContext ctx, IBulkImportFramework framework, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.ImportsManage);
            var resolvedLocale = string.IsNullOrWhiteSpace(locale) ? await ctx.ResolveLocaleAsync(ctx.RequireTenant(), ctx.RequestServices.GetRequiredService<ITenantContext>().UserId, ct) : locale!;
            var bytes = await framework.GetErrorReportAsync(ctx.RequireTenant(), id, resolvedLocale, ct);
            return Results.File(bytes, "text/csv", $"import-{id}-errors.csv");
        });
        bulk.MapPost("/imports/{id:guid}/cancel", async (Guid id, HttpContext ctx, IBulkImportFramework framework, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.ImportsManage);
            await framework.CancelAsync(ctx.RequireTenant(), id, ct);
            return Results.Ok(new { cancelled = true });
        });
        bulk.MapPost("/exports", async (ExportRequestDto req, HttpContext ctx, DataGovernanceService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.ExportsManage);
            return await ctx.WithIdempotencyAsync(async () =>
            {
                var result = await svc.RequestTenantExportAsync(ctx.RequireTenant(), tc.UserId, req.Format, ct);
                return (200, (object)new { exportId = result.Export.Id, downloadToken = result.RawDownloadToken, expiresAtUtc = result.Export.ExpiresAtUtc, exportType = result.Export.ExportType });
            });
        });
        bulk.MapGet("/exports/{id:guid}/download", async (Guid id, HttpContext ctx, DataGovernanceService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.ExportsManage);
            var token = ctx.Request.Headers["X-Download-Token"].FirstOrDefault() ?? ctx.Request.Query["token"].FirstOrDefault() ?? throw new ErpException(404, ErrorCodes.NotFound, "Export not found.");
            var file = await svc.DownloadExportAsync(ctx.RequireTenant(), id, token, tc.UserId, ct);
            var contentType = file.Format == "csv" ? "text/csv" : "application/json";
            var extension = file.Format == "csv" ? "csv" : "json";
            return Results.File(file.Content, contentType, $"export-{id}.{extension}");
        });

        // Data governance
        var dg = app.MapGroup("/api/app");
        dg.MapGet("/retention-policies", async (HttpContext ctx, DataGovernanceService svc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.DataGovernanceManage);
            return Results.Ok(await svc.ListRetentionAsync(ctx.RequireTenant(), ct));
        });
        dg.MapPut("/retention-policies", async (RetentionRequest req, HttpContext ctx, DataGovernanceService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.DataGovernanceManage);
            return Results.Ok(await svc.SetRetentionAsync(ctx.RequireTenant(), req.DataCategory, req.RetentionDays, tc.UserId, ct));
        });
        dg.MapPost("/retention/cleanup-documents", async (HttpContext ctx, DataGovernanceService svc, ITenantContext tc, DateTime? asOfUtc, CancellationToken ct) =>
        {
            await ctx.RequirePermissionAsync(Permissions.DataGovernanceManage);
            return Results.Ok(await svc.DeleteExpiredDocumentsAsync(ctx.RequireTenant(), tc.UserId, asOfUtc, ct));
        });
    }
}
