using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Auditing;

namespace Erp.Application;

/// <summary>
/// Optional ABP audit-logging contributor bridge. It enriches ABP audit log
/// metadata with ERP request/tenant context while leaving the existing
/// hash-chained ERP audit trail as the authoritative compliance log.
/// </summary>
public sealed class ErpAbpAuditLogContributor : AuditLogContributor
{
    public const string HashChainComment = "ERP hash-chain audit remains authoritative.";

    public override void PreContribute(AuditLogContributionContext context)
    {
        var tenantContext = context.ServiceProvider.GetService<ITenantContext>();
        if (tenantContext is null) return;

        var info = context.AuditInfo;
        if (string.IsNullOrWhiteSpace(info.CorrelationId)) info.CorrelationId = tenantContext.CorrelationId;
        if (string.IsNullOrWhiteSpace(info.ClientIpAddress)) info.ClientIpAddress = tenantContext.IpAddress;
        info.TenantId ??= tenantContext.TenantId;
        info.UserId ??= tenantContext.UserId;
        if (!info.Comments.Contains(HashChainComment)) info.Comments.Add(HashChainComment);
    }

    public override void PostContribute(AuditLogContributionContext context)
    {
        var tenantContext = context.ServiceProvider.GetService<ITenantContext>();
        context.AuditInfo.ExtraProperties["ErpHashChainAuditAuthoritative"] = true;
        if (tenantContext?.TenantId is Guid tenantId)
        {
            context.AuditInfo.ExtraProperties["ErpTenantId"] = tenantId.ToString("D");
        }
    }
}
