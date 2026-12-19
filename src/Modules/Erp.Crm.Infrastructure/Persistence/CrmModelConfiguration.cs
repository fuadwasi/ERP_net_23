using Erp.Application;
using Erp.Domain.Entities;
using Erp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Erp.Modules.Crm.Infrastructure.Persistence;

public sealed class CrmModelConfiguration : IErpModelConfiguration
{
    public void Configure(ModelBuilder modelBuilder, ITenantContext tenantContext)
    {
        modelBuilder.Entity<CrmCustomer>(e =>
        {
            e.HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.IsActive, x.Name });
        });

        modelBuilder.Entity<CrmProduct>(e =>
        {
            e.HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.IsActive, x.Name });
        });

        modelBuilder.Entity<CrmPriceList>(e =>
        {
            e.ToTable("CrmPriceLists", tb => tb.HasCheckConstraint("CK_CrmPriceLists_Currency", "[Currency] = 'BDT'"));
            e.HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.IsActive });
        });

        modelBuilder.Entity<CrmPriceListItem>(e =>
        {
            e.ToTable("CrmPriceListItems", tb =>
            {
                tb.HasCheckConstraint("CK_CrmPriceListItems_Version", "[Version] >= 1");
                tb.HasCheckConstraint("CK_CrmPriceListItems_UnitPrice", "[UnitPrice] >= 0");
            });
            e.HasIndex(x => new { x.TenantId, x.PriceListId, x.Version, x.ProductId }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.PriceListId, x.Version });
            e.HasOne<CrmPriceList>().WithMany().HasForeignKey(x => x.PriceListId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<CrmProduct>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<CrmSalesperson>(e =>
        {
            e.HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.UserId }).IsUnique().HasFilter("[UserId] IS NOT NULL");
            e.HasIndex(x => new { x.TenantId, x.MembershipId });
            e.HasIndex(x => new { x.TenantId, x.IsActive });
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<CrmDeal>(e =>
        {
            e.Property(x => x.RowVersion).IsRowVersion();
            e.ToTable("CrmDeals", tb =>
            {
                tb.HasCheckConstraint("CK_CrmDeals_Stage", "[Stage] IN ('Open','Won','Lost')");
                tb.HasCheckConstraint("CK_CrmDeals_ExpectedAmount", "[ExpectedAmount] >= 0");
                tb.HasCheckConstraint("CK_CrmDeals_WonPair", "([WonAtUtc] IS NULL AND [WonQuotationId] IS NULL) OR ([WonAtUtc] IS NOT NULL AND [WonQuotationId] IS NOT NULL)");
                tb.HasCheckConstraint("CK_CrmDeals_LostFields", "([LostAtUtc] IS NULL AND [LostByUserId] IS NULL AND [LostReasonCode] IS NULL) OR ([LostAtUtc] IS NOT NULL AND [LostByUserId] IS NOT NULL AND [LostReasonCode] IS NOT NULL)");
                tb.HasCheckConstraint("CK_CrmDeals_LostOther", "[LostReasonCode] IS NULL OR [LostReasonCode] <> 'Other' OR ([LostReasonText] IS NOT NULL AND LEN(LTRIM(RTRIM([LostReasonText]))) > 0)");
            });
            e.HasIndex(x => new { x.TenantId, x.DealNumber }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.Stage, x.OwnerSalespersonId });
            e.HasIndex(x => new { x.TenantId, x.CustomerId });
            e.HasIndex(x => new { x.TenantId, x.WonAtUtc });
            e.HasIndex(x => new { x.TenantId, x.LostAtUtc });
            e.HasOne<CrmCustomer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<CrmSalesperson>().WithMany().HasForeignKey(x => x.OwnerSalespersonId).OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<CrmQuotation>(e =>
        {
            e.Property(x => x.RowVersion).IsRowVersion();
            e.ToTable("CrmQuotations", tb =>
            {
                tb.HasCheckConstraint("CK_CrmQuotations_Status", "[Status] IN ('Draft','Sent','Accepted','Rejected','Expired','Withdrawn','Cancelled')");
                tb.HasCheckConstraint("CK_CrmQuotations_ApprovalStatus", "[ApprovalStatus] IN ('NotRequired','Pending','Approved','Rejected')");
                tb.HasCheckConstraint("CK_CrmQuotations_Version", "[VersionNumber] >= 1");
                tb.HasCheckConstraint("CK_CrmQuotations_Total", "[TotalAmount] >= 0");
                tb.HasCheckConstraint("CK_CrmQuotations_Currency", "[Currency] = 'BDT'");
                tb.HasCheckConstraint("CK_CrmQuotations_CancelReason", "[CancelReason] IS NULL OR [CancelReason] IN ('AcceptedOtherVersion','DiscardedDraft','DealLost')");
                tb.HasCheckConstraint("CK_CrmQuotations_AcceptanceChannel", "[AcceptanceChannel] IS NULL OR [AcceptanceChannel] IN ('SignedCopy','Email','PhoneNote','Other')");
            });
            e.HasIndex(x => new { x.TenantId, x.DealId, x.VersionNumber }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.Status, x.ValidUntilUtc });
            e.HasIndex(x => new { x.TenantId, x.Status, x.SentAtUtc });
            e.HasIndex(x => new { x.TenantId, x.SentAtUtc });
            e.HasIndex(x => new { x.TenantId, x.Status, x.AcceptedAtUtc });
            e.HasIndex(x => new { x.TenantId, x.DealId }).HasFilter("[Status] = 'Accepted'").IsUnique();
            e.HasOne<CrmDeal>().WithMany().HasForeignKey(x => x.DealId).OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<CrmQuotationLine>(e =>
        {
            e.ToTable("CrmQuotationLines", tb =>
            {
                tb.HasCheckConstraint("CK_CrmQuotationLines_Quantity", "[Quantity] >= 1");
                tb.HasCheckConstraint("CK_CrmQuotationLines_UnitPrice", "[UnitPriceSnapshot] >= 0");
                tb.HasCheckConstraint("CK_CrmQuotationLines_LineTotal", "[LineTotal] >= 0");
            });
            e.HasIndex(x => new { x.TenantId, x.QuotationId });
            e.HasOne<CrmQuotation>().WithMany().HasForeignKey(x => x.QuotationId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<CrmProduct>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<CrmPriceList>().WithMany().HasForeignKey(x => x.PriceListId).OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<CrmQuotationApproval>(e =>
        {
            e.ToTable("CrmQuotationApprovals", tb => tb.HasCheckConstraint("CK_CrmQuotationApprovals_Decision", "[Decision] IN ('Pending','Approved','Rejected')"));
            e.HasIndex(x => new { x.TenantId, x.QuotationId, x.RequestedAtUtc });
            e.HasOne<CrmQuotation>().WithMany().HasForeignKey(x => x.QuotationId).OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<CrmQuotationEvidence>(e =>
        {
            e.ToTable("CrmQuotationEvidence", tb => tb.HasCheckConstraint("CK_CrmQuotationEvidence_Type", "[Type] IN ('SignedCopy','Email','PhoneNote','Other')"));
            e.HasIndex(x => new { x.TenantId, x.QuotationId });
            e.HasOne<CrmQuotation>().WithMany().HasForeignKey(x => x.QuotationId).OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<CrmQuotationPdf>(e =>
        {
            e.HasIndex(x => new { x.TenantId, x.QuotationId }).IsUnique();
            e.HasOne<CrmQuotation>().WithMany().HasForeignKey(x => x.QuotationId).OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<CrmIdempotencyKey>(e =>
        {
            e.HasIndex(x => new { x.TenantId, x.Key, x.OperationScope, x.ActorUserId }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.ExpiresAtUtc });
        });

        modelBuilder.Entity<CrmNoticeLog>(e =>
        {
            e.HasIndex(x => new { x.TenantId, x.DedupeKey }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.QuotationId });
            e.HasOne<CrmQuotation>().WithMany().HasForeignKey(x => x.QuotationId).OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<CrmSetting>(e =>
        {
            e.HasIndex(x => new { x.TenantId, x.Key }).IsUnique();
        });
    }
}
