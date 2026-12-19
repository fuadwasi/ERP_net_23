using Erp.Application;
using Erp.Domain.Entities;
using Microsoft.Extensions.Configuration;

namespace Erp.Modules.Crm.Application;

public sealed partial class CrmService
{
    public async Task<CrmDemoSeedResult> SeedDemoDataAsync(Guid tenantId, CrmDemoSeedRequest request, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.DemoDataManage, ct: ct);
        var (_, userId) = ActorIds();
        if (!_configuration.GetValue("Crm:DemoData:Enabled", false))
            throw new ErpException(403, ErrorCodes.Forbidden, "CRM demo data seeding is disabled in this environment.");
        if (request.Reset && !_configuration.GetValue("Crm:DemoData:ResetEnabled", false))
            throw new ErpException(403, ErrorCodes.Forbidden, "CRM demo data reset is disabled.");
        var requested = (request.Profile ?? string.Empty).Trim();
        if (!new[] { "AcmeScenario", "BulkVolume", "Both" }.Contains(requested, StringComparer.OrdinalIgnoreCase))
            throw new ErpException(422, ErrorCodes.ValidationFailed, "profile must be AcmeScenario, BulkVolume or Both.", new { field = "profile" });
        if (request.Reset)
            throw new ErpException(409, ErrorCodes.Conflict, "Reset requires an external verified database backup workflow and is not performed automatically.");

        CrmDemoSeedResult result;
        if (string.Equals(requested, "Both", StringComparison.OrdinalIgnoreCase))
        {
            var acme = await _demoSeeder.SeedAsync(tenantId, "AcmeScenario", false, ct);
            var bulk = await _demoSeeder.SeedAsync(tenantId, "BulkVolume", false, ct);
            var created = MergeCounts(acme.Created, bulk.Created);
            var existing = MergeCounts(acme.Existing, bulk.Existing);
            result = new CrmDemoSeedResult("Both", tenantId, acme.AlreadySeeded && bulk.AlreadySeeded, created, existing);
        }
        else
        {
            var profile = string.Equals(requested, "BulkVolume", StringComparison.OrdinalIgnoreCase) ? "BulkVolume" : "AcmeScenario";
            result = await _demoSeeder.SeedAsync(tenantId, profile, false, ct);
        }
        await InvalidateMetadataAsync(tenantId, ct);
        await AppendAuditAsync(tenantId, "crm.demo_data.seed", "CrmDemoData", tenantId, new
        {
            result.Profile,
            result.AlreadySeeded,
            created = result.Created,
            existing = result.Existing
        }, userId, ct);
        return result;
    }

    private static Dictionary<string, int> MergeCounts(Dictionary<string, int> left, Dictionary<string, int> right)
    {
        var merged = new Dictionary<string, int>(left, StringComparer.Ordinal);
        foreach (var kv in right) merged[kv.Key] = merged.TryGetValue(kv.Key, out var current) ? current + kv.Value : kv.Value;
        return merged;
    }
}
