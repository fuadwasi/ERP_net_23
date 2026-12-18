using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class EmployeeProfileEnhancements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AttendanceRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeReference = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    WorkDate = table.Column<DateOnly>(type: "date", nullable: false),
                    CheckInUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CheckOutUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    WorkHours = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceRecords", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "EmployeeCareerEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeReference = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    EffectiveDate = table.Column<DateOnly>(type: "date", nullable: false),
                    PreviousPosition = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    NewPosition = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    Score = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    Details = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RecordedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployeeCareerEvents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LeaveAllocations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeReference = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    LeaveTypeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Year = table.Column<int>(type: "int", nullable: false),
                    AllocatedDays = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    UsedDays = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeaveAllocations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LeaveRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeReference = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    LeaveTypeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Days = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeaveRequests", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LeaveTypes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    AnnualAllocationDays = table.Column<int>(type: "int", nullable: false),
                    IsPaid = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeaveTypes", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecords_TenantId_EmployeeReference_WorkDate",
                table: "AttendanceRecords",
                columns: new[] { "TenantId", "EmployeeReference", "WorkDate" });

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeCareerEvents_TenantId_EmployeeReference_EffectiveDate",
                table: "EmployeeCareerEvents",
                columns: new[] { "TenantId", "EmployeeReference", "EffectiveDate" });

            migrationBuilder.CreateIndex(
                name: "IX_LeaveAllocations_TenantId_EmployeeReference_Year_LeaveTypeId",
                table: "LeaveAllocations",
                columns: new[] { "TenantId", "EmployeeReference", "Year", "LeaveTypeId" });

            migrationBuilder.CreateIndex(
                name: "IX_LeaveRequests_TenantId_EmployeeReference_StartDate",
                table: "LeaveRequests",
                columns: new[] { "TenantId", "EmployeeReference", "StartDate" });

            migrationBuilder.CreateIndex(
                name: "IX_LeaveTypes_TenantId_Code",
                table: "LeaveTypes",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.Sql(@"ALTER SECURITY POLICY dbo.TenantStrictPolicy
    ADD FILTER PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.EmployeeCareerEvents,
    ADD FILTER PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.AttendanceRecords,
    ADD FILTER PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.LeaveTypes,
    ADD FILTER PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.LeaveAllocations,
    ADD FILTER PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.LeaveRequests,
    ADD BLOCK PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.EmployeeCareerEvents,
    ADD BLOCK PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.AttendanceRecords,
    ADD BLOCK PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.LeaveTypes,
    ADD BLOCK PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.LeaveAllocations,
    ADD BLOCK PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.LeaveRequests;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"ALTER SECURITY POLICY dbo.TenantStrictPolicy
    DROP FILTER PREDICATE ON dbo.EmployeeCareerEvents,
    DROP FILTER PREDICATE ON dbo.AttendanceRecords,
    DROP FILTER PREDICATE ON dbo.LeaveTypes,
    DROP FILTER PREDICATE ON dbo.LeaveAllocations,
    DROP FILTER PREDICATE ON dbo.LeaveRequests,
    DROP BLOCK PREDICATE ON dbo.EmployeeCareerEvents,
    DROP BLOCK PREDICATE ON dbo.AttendanceRecords,
    DROP BLOCK PREDICATE ON dbo.LeaveTypes,
    DROP BLOCK PREDICATE ON dbo.LeaveAllocations,
    DROP BLOCK PREDICATE ON dbo.LeaveRequests;");
            migrationBuilder.DropTable(
                name: "AttendanceRecords");

            migrationBuilder.DropTable(
                name: "EmployeeCareerEvents");

            migrationBuilder.DropTable(
                name: "LeaveAllocations");

            migrationBuilder.DropTable(
                name: "LeaveRequests");

            migrationBuilder.DropTable(
                name: "LeaveTypes");
        }
    }
}
