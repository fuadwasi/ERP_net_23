using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CrmQuotationsModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CrmCustomers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    ContactName = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Phone = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    City = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    Address = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrmCustomers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CrmIdempotencyKeys",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Key = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    OperationScope = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ActorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    StatusCode = table.Column<int>(type: "int", nullable: false),
                    ResponseJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrmIdempotencyKeys", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CrmPriceLists",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrmPriceLists", x => x.Id);
                    table.CheckConstraint("CK_CrmPriceLists_Currency", "[Currency] = 'BDT'");
                });

            migrationBuilder.CreateTable(
                name: "CrmProducts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrmProducts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CrmSalespeople",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    MembershipId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EmployeeReference = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    DisplayName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Code = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrmSalespeople", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CrmSalespeople_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CrmSettings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Key = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrmSettings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CrmPriceListItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PriceListId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    EffectiveFromUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EffectiveToUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrmPriceListItems", x => x.Id);
                    table.CheckConstraint("CK_CrmPriceListItems_UnitPrice", "[UnitPrice] >= 0");
                    table.CheckConstraint("CK_CrmPriceListItems_Version", "[Version] >= 1");
                    table.ForeignKey(
                        name: "FK_CrmPriceListItems_CrmPriceLists_PriceListId",
                        column: x => x.PriceListId,
                        principalTable: "CrmPriceLists",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CrmPriceListItems_CrmProducts_ProductId",
                        column: x => x.ProductId,
                        principalTable: "CrmProducts",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CrmDeals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DealNumber = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CustomerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OwnerSalespersonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ExpectedAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Stage = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    WonAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    WonQuotationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LostAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LostByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LostReasonCode = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    LostReasonText = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    ExpectedCloseDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrmDeals", x => x.Id);
                    table.CheckConstraint("CK_CrmDeals_ExpectedAmount", "[ExpectedAmount] >= 0");
                    table.CheckConstraint("CK_CrmDeals_LostFields", "([LostAtUtc] IS NULL AND [LostByUserId] IS NULL AND [LostReasonCode] IS NULL) OR ([LostAtUtc] IS NOT NULL AND [LostByUserId] IS NOT NULL AND [LostReasonCode] IS NOT NULL)");
                    table.CheckConstraint("CK_CrmDeals_LostOther", "[LostReasonCode] IS NULL OR [LostReasonCode] <> 'Other' OR ([LostReasonText] IS NOT NULL AND LEN(LTRIM(RTRIM([LostReasonText]))) > 0)");
                    table.CheckConstraint("CK_CrmDeals_Stage", "[Stage] IN ('Open','Won','Lost')");
                    table.CheckConstraint("CK_CrmDeals_WonPair", "([WonAtUtc] IS NULL AND [WonQuotationId] IS NULL) OR ([WonAtUtc] IS NOT NULL AND [WonQuotationId] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_CrmDeals_CrmCustomers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "CrmCustomers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CrmDeals_CrmSalespeople_OwnerSalespersonId",
                        column: x => x.OwnerSalespersonId,
                        principalTable: "CrmSalespeople",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CrmQuotations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DealId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VersionNumber = table.Column<int>(type: "int", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    ApprovalStatus = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    LastApprovalInvalidated = table.Column<bool>(type: "bit", nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    TotalAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ContentHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    SnapshotJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SentAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SentByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ValidUntilUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AcceptedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AcceptedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AcceptanceEvidenceRef = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    AcceptanceChannel = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    AcceptanceEvidenceType = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    AcceptanceDocumentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RejectedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RejectedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RejectionNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    WithdrawnAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    WithdrawnByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    WithdrawalReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CancelledAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CancelReason = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    ExpiredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrmQuotations", x => x.Id);
                    table.CheckConstraint("CK_CrmQuotations_AcceptanceChannel", "[AcceptanceChannel] IS NULL OR [AcceptanceChannel] IN ('SignedCopy','Email','PhoneNote','Other')");
                    table.CheckConstraint("CK_CrmQuotations_ApprovalStatus", "[ApprovalStatus] IN ('NotRequired','Pending','Approved','Rejected')");
                    table.CheckConstraint("CK_CrmQuotations_CancelReason", "[CancelReason] IS NULL OR [CancelReason] IN ('AcceptedOtherVersion','DiscardedDraft','DealLost')");
                    table.CheckConstraint("CK_CrmQuotations_Currency", "[Currency] = 'BDT'");
                    table.CheckConstraint("CK_CrmQuotations_Status", "[Status] IN ('Draft','Sent','Accepted','Rejected','Expired','Withdrawn','Cancelled')");
                    table.CheckConstraint("CK_CrmQuotations_Total", "[TotalAmount] >= 0");
                    table.CheckConstraint("CK_CrmQuotations_Version", "[VersionNumber] >= 1");
                    table.ForeignKey(
                        name: "FK_CrmQuotations_CrmDeals_DealId",
                        column: x => x.DealId,
                        principalTable: "CrmDeals",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CrmNoticeLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    QuotationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NoticeType = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    DedupeKey = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrmNoticeLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CrmNoticeLogs_CrmQuotations_QuotationId",
                        column: x => x.QuotationId,
                        principalTable: "CrmQuotations",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CrmQuotationApprovals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    QuotationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContentHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    RequestedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Decision = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    DecidedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DecidedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Comment = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrmQuotationApprovals", x => x.Id);
                    table.CheckConstraint("CK_CrmQuotationApprovals_Decision", "[Decision] IN ('Pending','Approved','Rejected')");
                    table.ForeignKey(
                        name: "FK_CrmQuotationApprovals_CrmQuotations_QuotationId",
                        column: x => x.QuotationId,
                        principalTable: "CrmQuotations",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CrmQuotationEvidence",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    QuotationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Reference = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                    DocumentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RecordedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecordedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrmQuotationEvidence", x => x.Id);
                    table.CheckConstraint("CK_CrmQuotationEvidence_Type", "[Type] IN ('SignedCopy','Email','PhoneNote','Other')");
                    table.ForeignKey(
                        name: "FK_CrmQuotationEvidence_CrmQuotations_QuotationId",
                        column: x => x.QuotationId,
                        principalTable: "CrmQuotations",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CrmQuotationLines",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    QuotationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductCodeSnapshot = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ProductNameSnapshot = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    PriceListId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PriceListVersion = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    UnitPriceSnapshot = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    LineTotal = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrmQuotationLines", x => x.Id);
                    table.CheckConstraint("CK_CrmQuotationLines_LineTotal", "[LineTotal] >= 0");
                    table.CheckConstraint("CK_CrmQuotationLines_Quantity", "[Quantity] >= 1");
                    table.CheckConstraint("CK_CrmQuotationLines_UnitPrice", "[UnitPriceSnapshot] >= 0");
                    table.ForeignKey(
                        name: "FK_CrmQuotationLines_CrmPriceLists_PriceListId",
                        column: x => x.PriceListId,
                        principalTable: "CrmPriceLists",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CrmQuotationLines_CrmProducts_ProductId",
                        column: x => x.ProductId,
                        principalTable: "CrmProducts",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CrmQuotationLines_CrmQuotations_QuotationId",
                        column: x => x.QuotationId,
                        principalTable: "CrmQuotations",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CrmQuotationPdfs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    QuotationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContentHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    SourceContentHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    DocumentStorageKey = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    FileName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    GeneratedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GeneratedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrmQuotationPdfs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CrmQuotationPdfs_CrmQuotations_QuotationId",
                        column: x => x.QuotationId,
                        principalTable: "CrmQuotations",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_AuditEvents_TenantId_ResourceType_ResourceId_OccurredAtUtc",
                table: "AuditEvents",
                columns: new[] { "TenantId", "ResourceType", "ResourceId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmCustomers_TenantId_Code",
                table: "CrmCustomers",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CrmCustomers_TenantId_IsActive_Name",
                table: "CrmCustomers",
                columns: new[] { "TenantId", "IsActive", "Name" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmDeals_CustomerId",
                table: "CrmDeals",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmDeals_OwnerSalespersonId",
                table: "CrmDeals",
                column: "OwnerSalespersonId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmDeals_TenantId_CustomerId",
                table: "CrmDeals",
                columns: new[] { "TenantId", "CustomerId" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmDeals_TenantId_DealNumber",
                table: "CrmDeals",
                columns: new[] { "TenantId", "DealNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CrmDeals_TenantId_LostAtUtc",
                table: "CrmDeals",
                columns: new[] { "TenantId", "LostAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmDeals_TenantId_Stage_OwnerSalespersonId",
                table: "CrmDeals",
                columns: new[] { "TenantId", "Stage", "OwnerSalespersonId" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmDeals_TenantId_WonAtUtc",
                table: "CrmDeals",
                columns: new[] { "TenantId", "WonAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmIdempotencyKeys_TenantId_ExpiresAtUtc",
                table: "CrmIdempotencyKeys",
                columns: new[] { "TenantId", "ExpiresAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmIdempotencyKeys_TenantId_Key_OperationScope_ActorUserId",
                table: "CrmIdempotencyKeys",
                columns: new[] { "TenantId", "Key", "OperationScope", "ActorUserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CrmNoticeLogs_QuotationId",
                table: "CrmNoticeLogs",
                column: "QuotationId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmNoticeLogs_TenantId_DedupeKey",
                table: "CrmNoticeLogs",
                columns: new[] { "TenantId", "DedupeKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CrmNoticeLogs_TenantId_QuotationId",
                table: "CrmNoticeLogs",
                columns: new[] { "TenantId", "QuotationId" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmPriceListItems_PriceListId",
                table: "CrmPriceListItems",
                column: "PriceListId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmPriceListItems_ProductId",
                table: "CrmPriceListItems",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmPriceListItems_TenantId_PriceListId_Version",
                table: "CrmPriceListItems",
                columns: new[] { "TenantId", "PriceListId", "Version" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmPriceListItems_TenantId_PriceListId_Version_ProductId",
                table: "CrmPriceListItems",
                columns: new[] { "TenantId", "PriceListId", "Version", "ProductId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CrmPriceLists_TenantId_Code",
                table: "CrmPriceLists",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CrmPriceLists_TenantId_IsActive",
                table: "CrmPriceLists",
                columns: new[] { "TenantId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmProducts_TenantId_Code",
                table: "CrmProducts",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CrmProducts_TenantId_IsActive_Name",
                table: "CrmProducts",
                columns: new[] { "TenantId", "IsActive", "Name" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmQuotationApprovals_QuotationId",
                table: "CrmQuotationApprovals",
                column: "QuotationId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmQuotationApprovals_TenantId_QuotationId_RequestedAtUtc",
                table: "CrmQuotationApprovals",
                columns: new[] { "TenantId", "QuotationId", "RequestedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmQuotationEvidence_QuotationId",
                table: "CrmQuotationEvidence",
                column: "QuotationId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmQuotationEvidence_TenantId_QuotationId",
                table: "CrmQuotationEvidence",
                columns: new[] { "TenantId", "QuotationId" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmQuotationLines_PriceListId",
                table: "CrmQuotationLines",
                column: "PriceListId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmQuotationLines_ProductId",
                table: "CrmQuotationLines",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmQuotationLines_QuotationId",
                table: "CrmQuotationLines",
                column: "QuotationId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmQuotationLines_TenantId_QuotationId",
                table: "CrmQuotationLines",
                columns: new[] { "TenantId", "QuotationId" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmQuotationPdfs_QuotationId",
                table: "CrmQuotationPdfs",
                column: "QuotationId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmQuotationPdfs_TenantId_QuotationId",
                table: "CrmQuotationPdfs",
                columns: new[] { "TenantId", "QuotationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CrmQuotations_DealId",
                table: "CrmQuotations",
                column: "DealId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmQuotations_TenantId_DealId",
                table: "CrmQuotations",
                columns: new[] { "TenantId", "DealId" },
                unique: true,
                filter: "[Status] = 'Accepted'");

            migrationBuilder.CreateIndex(
                name: "IX_CrmQuotations_TenantId_DealId_VersionNumber",
                table: "CrmQuotations",
                columns: new[] { "TenantId", "DealId", "VersionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CrmQuotations_TenantId_SentAtUtc",
                table: "CrmQuotations",
                columns: new[] { "TenantId", "SentAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmQuotations_TenantId_Status_AcceptedAtUtc",
                table: "CrmQuotations",
                columns: new[] { "TenantId", "Status", "AcceptedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmQuotations_TenantId_Status_SentAtUtc",
                table: "CrmQuotations",
                columns: new[] { "TenantId", "Status", "SentAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmQuotations_TenantId_Status_ValidUntilUtc",
                table: "CrmQuotations",
                columns: new[] { "TenantId", "Status", "ValidUntilUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmSalespeople_TenantId_Code",
                table: "CrmSalespeople",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CrmSalespeople_TenantId_IsActive",
                table: "CrmSalespeople",
                columns: new[] { "TenantId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmSalespeople_TenantId_MembershipId",
                table: "CrmSalespeople",
                columns: new[] { "TenantId", "MembershipId" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmSalespeople_TenantId_UserId",
                table: "CrmSalespeople",
                columns: new[] { "TenantId", "UserId" },
                unique: true,
                filter: "[UserId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CrmSalespeople_UserId",
                table: "CrmSalespeople",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmSettings_TenantId_Key",
                table: "CrmSettings",
                columns: new[] { "TenantId", "Key" },
                unique: true);

            migrationBuilder.Sql(@"ALTER SECURITY POLICY dbo.TenantStrictPolicy
    ADD FILTER PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.CrmCustomers,
    ADD FILTER PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.CrmProducts,
    ADD FILTER PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.CrmPriceLists,
    ADD FILTER PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.CrmPriceListItems,
    ADD FILTER PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.CrmSalespeople,
    ADD FILTER PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.CrmDeals,
    ADD FILTER PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.CrmQuotations,
    ADD FILTER PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.CrmQuotationLines,
    ADD FILTER PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.CrmQuotationApprovals,
    ADD FILTER PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.CrmQuotationEvidence,
    ADD FILTER PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.CrmQuotationPdfs,
    ADD FILTER PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.CrmIdempotencyKeys,
    ADD FILTER PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.CrmNoticeLogs,
    ADD FILTER PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.CrmSettings,
    ADD BLOCK PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.CrmCustomers,
    ADD BLOCK PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.CrmProducts,
    ADD BLOCK PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.CrmPriceLists,
    ADD BLOCK PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.CrmPriceListItems,
    ADD BLOCK PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.CrmSalespeople,
    ADD BLOCK PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.CrmDeals,
    ADD BLOCK PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.CrmQuotations,
    ADD BLOCK PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.CrmQuotationLines,
    ADD BLOCK PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.CrmQuotationApprovals,
    ADD BLOCK PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.CrmQuotationEvidence,
    ADD BLOCK PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.CrmQuotationPdfs,
    ADD BLOCK PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.CrmIdempotencyKeys,
    ADD BLOCK PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.CrmNoticeLogs,
    ADD BLOCK PREDICATE dbo.fn_TenantStrictPredicate(TenantId) ON dbo.CrmSettings;");
            migrationBuilder.Sql(@"ALTER TABLE dbo.CrmDeals ADD CONSTRAINT FK_CrmDeals_CrmQuotations_WonQuotationId FOREIGN KEY (WonQuotationId) REFERENCES dbo.CrmQuotations(Id);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"ALTER SECURITY POLICY dbo.TenantStrictPolicy
    DROP FILTER PREDICATE ON dbo.CrmCustomers,
    DROP FILTER PREDICATE ON dbo.CrmProducts,
    DROP FILTER PREDICATE ON dbo.CrmPriceLists,
    DROP FILTER PREDICATE ON dbo.CrmPriceListItems,
    DROP FILTER PREDICATE ON dbo.CrmSalespeople,
    DROP FILTER PREDICATE ON dbo.CrmDeals,
    DROP FILTER PREDICATE ON dbo.CrmQuotations,
    DROP FILTER PREDICATE ON dbo.CrmQuotationLines,
    DROP FILTER PREDICATE ON dbo.CrmQuotationApprovals,
    DROP FILTER PREDICATE ON dbo.CrmQuotationEvidence,
    DROP FILTER PREDICATE ON dbo.CrmQuotationPdfs,
    DROP FILTER PREDICATE ON dbo.CrmIdempotencyKeys,
    DROP FILTER PREDICATE ON dbo.CrmNoticeLogs,
    DROP FILTER PREDICATE ON dbo.CrmSettings,
    DROP BLOCK PREDICATE ON dbo.CrmCustomers,
    DROP BLOCK PREDICATE ON dbo.CrmProducts,
    DROP BLOCK PREDICATE ON dbo.CrmPriceLists,
    DROP BLOCK PREDICATE ON dbo.CrmPriceListItems,
    DROP BLOCK PREDICATE ON dbo.CrmSalespeople,
    DROP BLOCK PREDICATE ON dbo.CrmDeals,
    DROP BLOCK PREDICATE ON dbo.CrmQuotations,
    DROP BLOCK PREDICATE ON dbo.CrmQuotationLines,
    DROP BLOCK PREDICATE ON dbo.CrmQuotationApprovals,
    DROP BLOCK PREDICATE ON dbo.CrmQuotationEvidence,
    DROP BLOCK PREDICATE ON dbo.CrmQuotationPdfs,
    DROP BLOCK PREDICATE ON dbo.CrmIdempotencyKeys,
    DROP BLOCK PREDICATE ON dbo.CrmNoticeLogs,
    DROP BLOCK PREDICATE ON dbo.CrmSettings;");
            migrationBuilder.Sql(@"ALTER TABLE dbo.CrmDeals DROP CONSTRAINT FK_CrmDeals_CrmQuotations_WonQuotationId;");
            migrationBuilder.DropTable(
                name: "CrmIdempotencyKeys");

            migrationBuilder.DropTable(
                name: "CrmNoticeLogs");

            migrationBuilder.DropTable(
                name: "CrmPriceListItems");

            migrationBuilder.DropTable(
                name: "CrmQuotationApprovals");

            migrationBuilder.DropTable(
                name: "CrmQuotationEvidence");

            migrationBuilder.DropTable(
                name: "CrmQuotationLines");

            migrationBuilder.DropTable(
                name: "CrmQuotationPdfs");

            migrationBuilder.DropTable(
                name: "CrmSettings");

            migrationBuilder.DropTable(
                name: "CrmPriceLists");

            migrationBuilder.DropTable(
                name: "CrmProducts");

            migrationBuilder.DropTable(
                name: "CrmQuotations");

            migrationBuilder.DropTable(
                name: "CrmDeals");

            migrationBuilder.DropTable(
                name: "CrmCustomers");

            migrationBuilder.DropTable(
                name: "CrmSalespeople");

            migrationBuilder.DropIndex(
                name: "IX_AuditEvents_TenantId_ResourceType_ResourceId_OccurredAtUtc",
                table: "AuditEvents");
        }
    }
}
