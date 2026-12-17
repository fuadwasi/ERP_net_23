using Erp.Application;
using Erp.Domain.Entities;
using Erp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Erp.Modules.Operations.Infrastructure.Persistence;

public sealed class OperationsModelConfiguration : IErpModelConfiguration
{
    public void Configure(ModelBuilder modelBuilder, ITenantContext tenantContext)
    {
        modelBuilder.Entity<NumberSequence>().Property(x => x.RowVersion).IsRowVersion();
        modelBuilder.Entity<NumberSequence>().HasIndex(x => new { x.TenantId, x.Module, x.DocumentType, x.BranchReference, x.FinancialYear }).IsUnique();
        modelBuilder.Entity<ModuleRegistration>().HasIndex(x => x.ModuleId).IsUnique();
        modelBuilder.Entity<ImportBatch>().HasIndex(x => new { x.TenantId, x.IdempotencyKey }).IsUnique();
    }
}
