using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class EnsurePlatformTenantRls : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Extend SQL Server RLS defence-in-depth to the platform/tenant Address and EventLog tables.
            // fn_TenantStrictPredicate allows:
            //   - platform administrators (IsPlatformAdmin = 1) to read/write all rows including global TenantId NULL rows;
            //   - tenant sessions to read/write only rows matching their session TenantId.
            migrationBuilder.Sql(@"ALTER SECURITY POLICY dbo.TenantStrictPolicy
    ADD FILTER PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.Addresses,
    ADD FILTER PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.EventLogs,
    ADD BLOCK PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.Addresses,
    ADD BLOCK PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.EventLogs;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"ALTER SECURITY POLICY dbo.TenantStrictPolicy
    DROP FILTER PREDICATE ON dbo.Addresses,
    DROP FILTER PREDICATE ON dbo.EventLogs,
    DROP BLOCK PREDICATE ON dbo.Addresses,
    DROP BLOCK PREDICATE ON dbo.EventLogs;");
        }
    }
}
