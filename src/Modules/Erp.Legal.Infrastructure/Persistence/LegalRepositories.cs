using Erp.Application;
using Erp.Domain.Entities;
using Erp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Erp.Modules.Legal.Infrastructure.Persistence;

public sealed class LegalRepository : RepositoryBase<BangladeshLegalRuleSet>, ILegalRepository
{
    public LegalRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<BangladeshLegalRuleSet>> ListRuleSetsAsync(Guid? tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(r => r.TenantId == null || r.TenantId == tenantId).OrderBy(r => r.Code).ToListAsync(ct);
    public async Task<BangladeshLegalRuleSet?> GetRuleSetByIdAsync(Guid id, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.Id == id, ct);
    public async Task AddRuleSetAsync(BangladeshLegalRuleSet set, CancellationToken ct = default) => await Set.AddAsync(set, ct);
    public async Task<BangladeshLegalRuleSet?> GetRuleSetByCodeAsync(Guid? tenantId, string code, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.Code == code && (r.TenantId == null || r.TenantId == tenantId), ct);
    public async Task<IReadOnlyList<BangladeshLegalRuleVersion>> ListVersionsAsync(Guid ruleSetId, Guid? tenantId, CancellationToken ct = default) => await Db.BangladeshLegalRuleVersions.IgnoreQueryFilters().Where(v => v.RuleSetId == ruleSetId && (v.TenantId == null || v.TenantId == tenantId)).OrderBy(v => v.Version).ToListAsync(ct);
    public async Task<BangladeshLegalRuleVersion?> GetVersionByIdAsync(Guid id, CancellationToken ct = default) => await Db.BangladeshLegalRuleVersions.IgnoreQueryFilters().FirstOrDefaultAsync(v => v.Id == id, ct);
    public async Task AddVersionAsync(BangladeshLegalRuleVersion version, CancellationToken ct = default) => await Db.BangladeshLegalRuleVersions.AddAsync(version, ct);
    public async Task UpdateVersionAsync(BangladeshLegalRuleVersion version, CancellationToken ct = default) => Db.BangladeshLegalRuleVersions.Update(version);
    public async Task<IReadOnlyList<StatutoryCalendar>> ListCalendarsAsync(Guid? tenantId, CancellationToken ct = default) => await Db.StatutoryCalendars.IgnoreQueryFilters().Where(c => c.TenantId == null || c.TenantId == tenantId).OrderBy(c => c.Version).ToListAsync(ct);
    public async Task<StatutoryCalendar?> GetCalendarByIdAsync(Guid id, CancellationToken ct = default) => await Db.StatutoryCalendars.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.Id == id, ct);
    public async Task AddCalendarAsync(StatutoryCalendar calendar, CancellationToken ct = default) => await Db.StatutoryCalendars.AddAsync(calendar, ct);
    public async Task UpdateCalendarAsync(StatutoryCalendar calendar, CancellationToken ct = default) => Db.StatutoryCalendars.Update(calendar);
    public async Task<IReadOnlyList<StatutoryHoliday>> ListHolidaysAsync(Guid calendarId, CancellationToken ct = default) => await Db.StatutoryHolidays.Where(h => h.StatutoryCalendarId == calendarId).OrderBy(h => h.Date).ToListAsync(ct);
    public async Task AddHolidayAsync(StatutoryHoliday holiday, CancellationToken ct = default) => await Db.StatutoryHolidays.AddAsync(holiday, ct);
    public async Task<IReadOnlyList<StatutoryTemplate>> ListStatutoryTemplatesAsync(Guid? tenantId, string? templateKey = null, string? locale = null, CancellationToken ct = default)
    {
        var q = Db.StatutoryTemplates.IgnoreQueryFilters().Where(t => t.TenantId == null || t.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(templateKey)) q = q.Where(t => t.TemplateKey == templateKey);
        if (!string.IsNullOrWhiteSpace(locale)) q = q.Where(t => t.Locale == locale);
        return await q.OrderBy(t => t.TemplateKey).ThenBy(t => t.Locale).ThenBy(t => t.Version).ToListAsync(ct);
    }
    public async Task<StatutoryTemplate?> GetStatutoryTemplateByIdAsync(Guid id, CancellationToken ct = default) => await Db.StatutoryTemplates.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == id, ct);
    public async Task AddStatutoryTemplateAsync(StatutoryTemplate template, CancellationToken ct = default) => await Db.StatutoryTemplates.AddAsync(template, ct);
    public async Task UpdateStatutoryTemplateAsync(StatutoryTemplate template, CancellationToken ct = default) => Db.StatutoryTemplates.Update(template);
    public async Task AddSignoffAsync(LegalReviewSignoff signoff, CancellationToken ct = default) => await Db.LegalReviewSignoffs.AddAsync(signoff, ct);
    public async Task<IReadOnlyList<LegalReviewSignoff>> ListSignoffsAsync(Guid? tenantId, CancellationToken ct = default) => await Db.LegalReviewSignoffs.IgnoreQueryFilters().Where(s => s.TenantId == null || s.TenantId == tenantId).OrderByDescending(s => s.SignedAtUtc).ToListAsync(ct);
}
