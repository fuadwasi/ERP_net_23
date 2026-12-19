using System.Globalization;
using System.Text.Json;
using Erp.Application;
using Erp.Domain.Entities;

namespace Erp.Modules.Crm.Application;

public sealed class CrmDemoDataSeeder
{
    private readonly ICrmCustomerRepository _customers;
    private readonly ICrmProductRepository _products;
    private readonly ICrmPriceListRepository _priceLists;
    private readonly ICrmSalespersonRepository _salespeople;
    private readonly ICrmDealRepository _deals;
    private readonly ICrmQuotationRepository _quotations;
    private readonly ICrmSettingsRepository _settings;
    private readonly IUnitOfWork _uow;
    private readonly IAuditService _audit;
    private readonly IClock _clock;
    private readonly IUserRepository _users;
    private readonly ITenantMembershipRepository _memberships;
    private readonly IRoleRepository _roles;
    private readonly IRoleAssignmentRepository _assignments;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITenantRepository _tenants;
    private readonly ICommunicationService _communication;
    private readonly INotificationMessageRepository _notifications;
    private readonly Microsoft.Extensions.Configuration.IConfiguration _configuration;

    public CrmDemoDataSeeder(ICrmCustomerRepository customers, ICrmProductRepository products, ICrmPriceListRepository priceLists,
        ICrmSalespersonRepository salespeople, ICrmDealRepository deals, ICrmQuotationRepository quotations, ICrmSettingsRepository settings,
        IUnitOfWork uow, IAuditService audit, IClock clock, IUserRepository users, ITenantMembershipRepository memberships,
        IRoleRepository roles, IRoleAssignmentRepository assignments, IPasswordHasher passwordHasher, ITenantRepository tenants,
        ICommunicationService communication, INotificationMessageRepository notifications,
        Microsoft.Extensions.Configuration.IConfiguration configuration)
    {
        _customers = customers; _products = products; _priceLists = priceLists; _salespeople = salespeople;
        _deals = deals; _quotations = quotations; _settings = settings; _uow = uow; _audit = audit; _clock = clock;
        _users = users; _memberships = memberships; _roles = roles; _assignments = assignments; _passwordHasher = passwordHasher;
        _tenants = tenants; _communication = communication; _notifications = notifications; _configuration = configuration;
    }

    private sealed record LineSpec(Guid ProductId, string Code, string Name, Guid PriceListId, int Version, decimal UnitPrice, int Quantity);

    public async Task<CrmDemoSeedResult> SeedAsync(Guid tenantId, string profile, bool reset, CancellationToken ct = default)
    {
        var tenant = await _tenants.GetByIdAsync(tenantId, ct) ?? throw new ErpException(404, ErrorCodes.ResourceNotFound, "Tenant not found.");
        var markerKey = "Crm:Seed:" + profile;
        var marker = await _settings.GetAsync(tenantId, markerKey, ct);
        if (marker is not null && !string.IsNullOrWhiteSpace(marker.Value))
        {
            var existing = new Dictionary<string, int>();
            try { existing = JsonSerializer.Deserialize<Dictionary<string, int>>(marker.Value) ?? new Dictionary<string, int>(); } catch { }
            return new CrmDemoSeedResult(profile, tenantId, true, new Dictionary<string, int>(), existing);
        }
        return profile == "BulkVolume"
            ? await SeedBulkVolumeAsync(tenant, ct)
            : await SeedAcmeScenarioAsync(tenant, ct);
    }

    private async Task SaveMarkerAsync(Guid tenantId, string profile, Dictionary<string, int> counts, CancellationToken ct)
    {
        var key = "Crm:Seed:" + profile;
        var existing = await _settings.GetAsync(tenantId, key, ct);
        if (existing is null)
            await _settings.AddAsync(new CrmSetting { TenantId = tenantId, Key = key, Value = JsonSerializer.Serialize(counts), UpdatedAtUtc = _clock.UtcNow }, ct);
        else
        {
            existing.Value = JsonSerializer.Serialize(counts); existing.UpdatedAtUtc = _clock.UtcNow;
            await _settings.UpdateAsync(existing, ct);
        }
        await _uow.SaveChangesAsync(ct);
    }

    private async Task EnsureCapacityAsync(Guid tenantId, int neededNewMemberships, CancellationToken ct)
    {
        var tenant = await _tenants.GetByIdAsync(tenantId, ct) ?? throw new ErpException(404, ErrorCodes.ResourceNotFound, "Tenant not found.");
        if (tenant.MaxUsers <= 0) return;
        var current = (await _memberships.ListByTenantAsync(tenantId, ct)).Count;
        if (current + neededNewMemberships > tenant.MaxUsers)
            throw new ErpException(409, ErrorCodes.PlanUserLimitExceeded, "Seeding these CRM demo accounts would exceed the tenant user limit.");
    }

    private async Task<(User User, TenantMembership Membership)> EnsureUserAsync(Tenant tenant, string code, string displayName, string roleCode, bool active, CancellationToken ct)
    {
        var suffix = tenant.Code.ToLowerInvariant();
        var email = $"{code.ToLowerInvariant()}@{suffix}.crm.local";
        var normalized = email.ToUpperInvariant();
        var user = await _users.GetByNormalizedEmailAsync(normalized, ct);
        var now = _clock.UtcNow;
        if (user is null)
        {
            var password = _configuration["Seed:DemoPassword"] ?? _configuration["Crm:DemoData:Password"];
            if (string.IsNullOrWhiteSpace(password)) password = Guid.NewGuid().ToString("N") + "!aA1";
            user = new User
            {
                Email = email,
                NormalizedEmail = normalized,
                DisplayName = displayName,
                EmployeeId = $"CRM-{tenant.Code}-{code}",
                PhoneNumber = "+88017" + Math.Abs((tenant.Code + code).GetHashCode()).ToString("00000000")[..8],
                PasswordHash = _passwordHasher.Hash(password),
                PreferredLanguage = "en",
                Status = active ? Statuses.UserActive : Statuses.UserDisabled,
                SecurityStamp = Guid.NewGuid().ToString("N"),
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };
            await _users.AddAsync(user, ct);
            await _uow.SaveChangesAsync(ct);
        }
        var membership = await _memberships.GetByTenantAndUserAsync(tenant.Id, user.Id, ct);
        if (membership is null)
        {
            membership = new TenantMembership
            {
                TenantId = tenant.Id,
                UserId = user.Id,
                Status = active ? Statuses.MembershipActive : Statuses.MembershipDisabled,
                EmployeeReference = $"CRM-{tenant.Code}-{code}",
                JoinedAtUtc = now,
                UpdatedAtUtc = now
            };
            await _memberships.AddAsync(membership, ct);
            await _uow.SaveChangesAsync(ct);
        }
        var role = await FindRoleAsync(roleCode, ct);
        if (role is not null)
        {
            var existingAssignments = await _assignments.ListByMembershipAsync(membership.Id, ct);
            if (!existingAssignments.Any(a => a.RoleId == role.Id))
            {
                await _assignments.AddAsync(new RoleAssignment
                {
                    TenantId = tenant.Id,
                    MembershipId = membership.Id,
                    RoleId = role.Id,
                    DataScope = roleCode == CrmConstants.RoleCodes.SalesDirector ? "AllTenant" : "Own",
                    CreatedAtUtc = now
                }, ct);
                await _uow.SaveChangesAsync(ct);
            }
        }
        return (user, membership);
    }

    private async Task<Role?> FindRoleAsync(string code, CancellationToken ct)
    {
        var role = await _roles.GetByCodeAsync(null, code, ct);
        if (role is not null) return role;
        var all = await _roles.ListAsync(null, ct);
        return all.FirstOrDefault(r => string.Equals(r.Code, code, StringComparison.OrdinalIgnoreCase));
    }

    private async Task<CrmSalesperson> EnsureSalespersonAsync(Tenant tenant, string code, string displayName, User user, TenantMembership membership, bool active, CancellationToken ct)
    {
        var existing = await _salespeople.GetByCodeAsync(tenant.Id, code, ct);
        if (existing is not null) return existing;
        var now = _clock.UtcNow;
        var sp = new CrmSalesperson
        {
            TenantId = tenant.Id,
            Code = code,
            DisplayName = displayName,
            UserId = user.Id,
            MembershipId = membership.Id,
            EmployeeReference = user.EmployeeId,
            IsActive = active,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        await _salespeople.AddAsync(sp, ct);
        await _uow.SaveChangesAsync(ct);
        return sp;
    }

    private async Task<CrmCustomer> EnsureCustomerAsync(Guid tenantId, string code, string name, string? contact, string? email, string? phone, string? city, bool active, CancellationToken ct)
    {
        var existing = await _customers.GetByCodeAsync(tenantId, code, ct);
        if (existing is not null) return existing;
        var now = _clock.UtcNow;
        var entity = new CrmCustomer
        {
            TenantId = tenantId,
            Code = code,
            Name = name,
            ContactName = contact,
            Email = email,
            Phone = phone,
            City = city,
            Address = city is null ? null : $"House 12, Road 5, {city}",
            IsActive = active,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        await _customers.AddAsync(entity, ct);
        return entity;
    }

    private async Task<CrmProduct> EnsureProductAsync(Guid tenantId, string code, string name, CancellationToken ct)
    {
        var existing = await _products.GetByCodeAsync(tenantId, code, ct);
        if (existing is not null) return existing;
        var now = _clock.UtcNow;
        var entity = new CrmProduct { TenantId = tenantId, Code = code, Name = name, IsActive = true, CreatedAtUtc = now, UpdatedAtUtc = now };
        await _products.AddAsync(entity, ct);
        return entity;
    }

    private async Task<CrmPriceList> EnsurePriceListAsync(Guid tenantId, string code, string name, CancellationToken ct)
    {
        var existing = await _priceLists.GetByCodeAsync(tenantId, code, ct);
        if (existing is not null) return existing;
        var now = _clock.UtcNow;
        var entity = new CrmPriceList { TenantId = tenantId, Code = code, Name = name, Currency = "BDT", IsActive = true, CreatedAtUtc = now, UpdatedAtUtc = now };
        await _priceLists.AddAsync(entity, ct);
        return entity;
    }

    private async Task EnsurePriceListItemAsync(Guid tenantId, Guid priceListId, int version, Guid productId, decimal price, bool active, CancellationToken ct)
    {
        if (await _priceLists.GetItemByVersionAsync(tenantId, priceListId, version, productId, ct) is not null) return;
        await _priceLists.AddItemAsync(new CrmPriceListItem
        {
            TenantId = tenantId,
            PriceListId = priceListId,
            Version = version,
            ProductId = productId,
            UnitPrice = price,
            IsActive = active,
            CreatedAtUtc = _clock.UtcNow
        }, ct);
    }

    private static DateTime Utc(int year, int month, int day, int hour = 10, int minute = 0, int second = 0)
        => new(year, month, day, hour, minute, second, DateTimeKind.Utc);

    private (CrmQuotation Quotation, List<CrmQuotationLine> Lines) BuildQuote(Guid tenantId, Guid dealId, int version, Guid creatorUserId,
        IEnumerable<LineSpec> specs, string status, string approvalStatus, DateTime createdAt, DateTime? sentAt = null, DateTime? acceptedAt = null,
        DateTime? validUntil = null, DateTime? rejectedAt = null, string? rejectionNote = null, DateTime? withdrawnAt = null,
        string? withdrawalReason = null, DateTime? cancelledAt = null, string? cancelReason = null, DateTime? expiredAt = null,
        Guid? acceptedBy = null, Guid? rejectedBy = null, Guid? withdrawnBy = null)
    {
        var quote = new CrmQuotation
        {
            TenantId = tenantId,
            DealId = dealId,
            VersionNumber = version,
            CreatedByUserId = creatorUserId,
            UpdatedByUserId = creatorUserId,
            Status = status,
            ApprovalStatus = approvalStatus,
            Currency = "BDT",
            CreatedAtUtc = createdAt,
            UpdatedAtUtc = createdAt,
            SentAtUtc = sentAt,
            SentByUserId = sentAt.HasValue ? creatorUserId : null,
            ValidUntilUtc = validUntil,
            AcceptedAtUtc = acceptedAt,
            AcceptedByUserId = acceptedAt.HasValue ? acceptedBy ?? creatorUserId : null,
            RejectedAtUtc = rejectedAt,
            RejectedByUserId = rejectedAt.HasValue ? rejectedBy ?? creatorUserId : null,
            RejectionNote = rejectionNote,
            WithdrawnAtUtc = withdrawnAt,
            WithdrawnByUserId = withdrawnAt.HasValue ? withdrawnBy ?? creatorUserId : null,
            WithdrawalReason = withdrawalReason,
            CancelledAtUtc = cancelledAt,
            CancelReason = cancelReason,
            ExpiredAtUtc = expiredAt
        };
        if (acceptedAt.HasValue)
        {
            quote.AcceptanceChannel = "SignedCopy"; quote.AcceptanceEvidenceType = "SignedCopy";
            quote.AcceptanceEvidenceRef = $"EVID-{dealId.ToString("N")[..8]}-v{version}";
        }
        var lines = specs.Select(s => new CrmQuotationLine
        {
            TenantId = tenantId,
            QuotationId = quote.Id,
            ProductId = s.ProductId,
            ProductCodeSnapshot = s.Code,
            ProductNameSnapshot = s.Name,
            PriceListId = s.PriceListId,
            PriceListVersion = s.Version,
            Quantity = s.Quantity,
            UnitPriceSnapshot = s.UnitPrice,
            LineTotal = CrmPricingPolicy.LineTotal(s.UnitPrice, s.Quantity),
            CreatedAtUtc = createdAt
        }).ToList();
        quote.TotalAmount = CrmPricingPolicy.QuotationTotal(lines);
        quote.ContentHash = CrmHash.Compute(lines, quote.TotalAmount, quote.Currency, quote.VersionNumber);
        quote.SnapshotJson = JsonSerializer.Serialize(new { quote.VersionNumber, quote.Currency, quote.TotalAmount, quote.ContentHash }, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        return (quote, lines);
    }

    private async Task<CrmDemoSeedResult> SeedAcmeScenarioAsync(Tenant tenant, CancellationToken ct)
    {
        var tid = tenant.Id;
        var counts = new Dictionary<string, int>();
        await EnsureCapacityAsync(tid, 5, ct);

        var rahimUser = await EnsureUserAsync(tenant, "rahim", "Rahim Uddin (Salesperson)", CrmConstants.RoleCodes.Salesperson, true, ct);
        var karimUser = await EnsureUserAsync(tenant, "karim", "Karim Mia (Salesperson)", CrmConstants.RoleCodes.Salesperson, true, ct);
        var directorUser = await EnsureUserAsync(tenant, "director", "Director Salma Khatun (Sales Director)", CrmConstants.RoleCodes.SalesDirector, true, ct);
        var adminUser = await EnsureUserAsync(tenant, "crmadmin", "CRM Admin", CrmConstants.RoleCodes.Admin, true, ct);
        var formerUser = await EnsureUserAsync(tenant, "former", "Former Salesperson", CrmConstants.RoleCodes.Salesperson, false, ct);
        var rahim = await EnsureSalespersonAsync(tenant, "SP-RAHIM", "Rahim Uddin", rahimUser.User, rahimUser.Membership, true, ct);
        var karim = await EnsureSalespersonAsync(tenant, "SP-KARIM", "Karim Mia", karimUser.User, karimUser.Membership, true, ct);
        var director = await EnsureSalespersonAsync(tenant, "SP-DIRECTOR", "Salma Khatun", directorUser.User, directorUser.Membership, true, ct);
        await EnsureSalespersonAsync(tenant, "SP-ADMIN", "CRM Admin", adminUser.User, adminUser.Membership, true, ct);
        var former = await EnsureSalespersonAsync(tenant, "SP-FORMER", "Former Salesperson", formerUser.User, formerUser.Membership, false, ct);
        counts["salespeople"] = 5;

        var hasan = await EnsureCustomerAsync(tid, "CUST-HASAN", "Mr Hasan", "Mr Hasan", "hasan@example.test", "+8801711111111", "Dhaka", true, ct);
        var rahman = await EnsureCustomerAsync(tid, "CUST-RAHMAN", "Rahman Enterprise", "Abdur Rahman", "rahman@example.test", "+8801711111112", "Dhaka", true, ct);
        var ctg = await EnsureCustomerAsync(tid, "CUST-CTG", "Chattogram Traders", "Nurul Hoque", "ctg@example.test", "+8801811111113", "Chattogram", true, ct);
        await EnsureCustomerAsync(tid, "CUST-INACTIVE", "Inactive Customer", "Inactive", "inactive@example.test", "+8801911111114", "Sylhet", false, ct);
        await _uow.SaveChangesAsync(ct);
        counts["customers"] = 4;

        var productDefs = new (string Code, string Name)[]
        {
            ("SOFA-3S", "Sofa 3-Seater"), ("CUSHION", "Cushion"), ("DINING-TABLE", "Dining Table"), ("CHAIR-WOOD", "Wooden Chair"),
            ("BED-KING", "King Bed"), ("WARDROBE-2D", "Wardrobe 2 Door"), ("BOOKSHELF", "Bookshelf"), ("CENTER-TABLE", "Center Table"),
            ("TV-CABINET", "TV Cabinet"), ("STUDY-DESK", "Study Desk"), ("WARDROBE-3D", "Wardrobe 3 Door"), ("CUSTOM-ODD", "Custom Work"),
            ("DISCONTINUED-ITEM", "Discontinued Armchair")
        };
        var productMap = new Dictionary<string, CrmProduct>(StringComparer.Ordinal);
        foreach (var (code, name) in productDefs) productMap[code] = await EnsureProductAsync(tid, code, name, ct);
        await _uow.SaveChangesAsync(ct);
        counts["products"] = productDefs.Length;

        var priceList = await EnsurePriceListAsync(tid, "ACME-2026", "Acme Furniture Price List 2026", ct);
        await _uow.SaveChangesAsync(ct);
        var prices = new Dictionary<string, decimal>(StringComparer.Ordinal)
        {
            ["SOFA-3S"] = 60000m,
            ["CUSHION"] = 1500m,
            ["DINING-TABLE"] = 48000m,
            ["CHAIR-WOOD"] = 4500m,
            ["BED-KING"] = 57000m,
            ["WARDROBE-2D"] = 42000m,
            ["BOOKSHELF"] = 18000m,
            ["CENTER-TABLE"] = 30000m,
            ["TV-CABINET"] = 36000m,
            ["STUDY-DESK"] = 22000m,
            ["WARDROBE-3D"] = 40000m,
            ["CUSTOM-ODD"] = 100001m,
            ["DISCONTINUED-ITEM"] = 12000m
        };
        foreach (var (code, price) in prices)
            await EnsurePriceListItemAsync(tid, priceList.Id, 1, productMap[code].Id, price, code != "DISCONTINUED-ITEM", ct);
        await EnsurePriceListItemAsync(tid, priceList.Id, 2, productMap["SOFA-3S"].Id, 65000m, true, ct);
        await _uow.SaveChangesAsync(ct);
        counts["priceLists"] = 1; counts["priceListItems"] = prices.Count + 1;

        LineSpec Line(string code, int qty, decimal? overridePrice = null, int version = 1)
        {
            var p = productMap[code];
            return new LineSpec(p.Id, p.Code, p.Name, priceList.Id, version, overridePrice ?? prices[code], qty);
        }

        var dealEntities = new List<(CrmDeal Deal, CrmQuotation? AcceptedQuote, List<CrmQuotation> Quotes, List<CrmQuotationLine> Lines, List<CrmQuotationApproval> Approvals, List<CrmQuotationEvidence> Evidence)>();
        CrmQuotation pendingApprovalQuote = null!;

        CrmDeal NewDeal(string number, Guid customerId, Guid ownerId, decimal expected, DateTime createdAt, string title)
            => new() { TenantId = tid, DealNumber = number, CustomerId = customerId, OwnerSalespersonId = ownerId, ExpectedAmount = expected, Stage = CrmConstants.DealStages.Open, Title = title, CreatedAtUtc = createdAt, UpdatedAtUtc = createdAt };

        // December 2026 dashboard scenario: 7 Won = BDT 420,000; 7 accepted; 18 sent in December.
        var w1 = NewDeal("DEAL-2026-9001", hasan.Id, rahim.Id, 60000m, Utc(2026, 11, 28), "Living room sofa set");
        var w1v2 = BuildQuote(tid, w1.Id, 2, rahimUser.User.Id, new[] { Line("SOFA-3S", 1, 60000m) }, CrmConstants.QuotationStatuses.Accepted, CrmConstants.ApprovalStatuses.NotRequired, Utc(2026, 12, 1, 8), Utc(2026, 12, 2), Utc(2026, 12, 5), Utc(2026, 12, 17));
        var w1v1 = BuildQuote(tid, w1.Id, 1, rahimUser.User.Id, new[] { Line("SOFA-3S", 1, 60000m) }, CrmConstants.QuotationStatuses.Cancelled, CrmConstants.ApprovalStatuses.NotRequired, Utc(2026, 11, 30, 8), Utc(2026, 12, 1, 9), cancelledAt: Utc(2026, 12, 5, 10), cancelReason: CrmConstants.CancelReasons.AcceptedOtherVersion);
        dealEntities.Add((w1, w1v2.Quotation, new List<CrmQuotation> { w1v1.Quotation, w1v2.Quotation }, w1v1.Lines.Concat(w1v2.Lines).ToList(), new List<CrmQuotationApproval>(), new List<CrmQuotationEvidence> { new() { TenantId = tid, QuotationId = w1v2.Quotation.Id, Type = "SignedCopy", Reference = w1v2.Quotation.AcceptanceEvidenceRef!, RecordedByUserId = rahimUser.User.Id, RecordedAtUtc = Utc(2026, 12, 5, 10) } }));

        var w2 = NewDeal("DEAL-2026-9002", rahman.Id, rahim.Id, 63000m, Utc(2026, 12, 1), "Office reception seating");
        var w2v1 = BuildQuote(tid, w2.Id, 1, rahimUser.User.Id, new[] { Line("SOFA-3S", 1, 60000m), Line("CUSHION", 2) }, CrmConstants.QuotationStatuses.Accepted, CrmConstants.ApprovalStatuses.NotRequired, Utc(2026, 12, 2, 8), Utc(2026, 12, 4), Utc(2026, 12, 7), Utc(2026, 12, 19));
        dealEntities.Add((w2, w2v1.Quotation, new List<CrmQuotation> { w2v1.Quotation }, w2v1.Lines, new List<CrmQuotationApproval>(), new List<CrmQuotationEvidence> { new() { TenantId = tid, QuotationId = w2v1.Quotation.Id, Type = "Email", Reference = w2v1.Quotation.AcceptanceEvidenceRef!, RecordedByUserId = rahimUser.User.Id, RecordedAtUtc = Utc(2026, 12, 7, 10) } }));

        var w3 = NewDeal("DEAL-2026-9003", ctg.Id, karim.Id, 48000m, Utc(2026, 12, 2), "Dining hall table");
        var w3v1 = BuildQuote(tid, w3.Id, 1, karimUser.User.Id, new[] { Line("DINING-TABLE", 1) }, CrmConstants.QuotationStatuses.Accepted, CrmConstants.ApprovalStatuses.NotRequired, Utc(2026, 12, 3, 8), Utc(2026, 12, 6), Utc(2026, 12, 9), Utc(2026, 12, 21));
        dealEntities.Add((w3, w3v1.Quotation, new List<CrmQuotation> { w3v1.Quotation }, w3v1.Lines, new List<CrmQuotationApproval>(), new List<CrmQuotationEvidence> { new() { TenantId = tid, QuotationId = w3v1.Quotation.Id, Type = "PhoneNote", Reference = w3v1.Quotation.AcceptanceEvidenceRef!, RecordedByUserId = karimUser.User.Id, RecordedAtUtc = Utc(2026, 12, 9, 10) } }));

        var w4 = NewDeal("DEAL-2026-9004", hasan.Id, rahim.Id, 120000m, Utc(2026, 12, 5), "Premium sofa pair (high value)");
        var w4v1 = BuildQuote(tid, w4.Id, 1, rahimUser.User.Id, new[] { Line("SOFA-3S", 2, 60000m) }, CrmConstants.QuotationStatuses.Accepted, CrmConstants.ApprovalStatuses.Approved, Utc(2026, 12, 5, 9), Utc(2026, 12, 8), Utc(2026, 12, 11), Utc(2026, 12, 23));
        var w4Approval = new CrmQuotationApproval { TenantId = tid, QuotationId = w4v1.Quotation.Id, ContentHash = w4v1.Quotation.ContentHash!, RequestedByUserId = rahimUser.User.Id, RequestedAtUtc = Utc(2026, 12, 7, 10), Decision = "Approved", DecidedByUserId = directorUser.User.Id, DecidedAtUtc = Utc(2026, 12, 7, 15), Comment = "Approved for customer" };
        w4v1.Quotation.ApprovalStatus = CrmConstants.ApprovalStatuses.Approved;
        dealEntities.Add((w4, w4v1.Quotation, new List<CrmQuotation> { w4v1.Quotation }, w4v1.Lines, new List<CrmQuotationApproval> { w4Approval }, new List<CrmQuotationEvidence> { new() { TenantId = tid, QuotationId = w4v1.Quotation.Id, Type = "SignedCopy", Reference = w4v1.Quotation.AcceptanceEvidenceRef!, RecordedByUserId = rahimUser.User.Id, RecordedAtUtc = Utc(2026, 12, 11, 10) } }));

        var w5 = NewDeal("DEAL-2026-9005", rahman.Id, karim.Id, 57000m, Utc(2026, 12, 6), "King bed for guest house");
        var w5v1 = BuildQuote(tid, w5.Id, 1, karimUser.User.Id, new[] { Line("BED-KING", 1) }, CrmConstants.QuotationStatuses.Accepted, CrmConstants.ApprovalStatuses.NotRequired, Utc(2026, 12, 7, 8), Utc(2026, 12, 10), Utc(2026, 12, 13), Utc(2026, 12, 25));
        dealEntities.Add((w5, w5v1.Quotation, new List<CrmQuotation> { w5v1.Quotation }, w5v1.Lines, new List<CrmQuotationApproval>(), new List<CrmQuotationEvidence> { new() { TenantId = tid, QuotationId = w5v1.Quotation.Id, Type = "Email", Reference = w5v1.Quotation.AcceptanceEvidenceRef!, RecordedByUserId = karimUser.User.Id, RecordedAtUtc = Utc(2026, 12, 13, 10) } }));

        var w6 = NewDeal("DEAL-2026-9006", ctg.Id, rahim.Id, 42000m, Utc(2026, 12, 8), "Wardrobe supply");
        var w6v1 = BuildQuote(tid, w6.Id, 1, rahimUser.User.Id, new[] { Line("WARDROBE-2D", 1) }, CrmConstants.QuotationStatuses.Accepted, CrmConstants.ApprovalStatuses.NotRequired, Utc(2026, 12, 9, 8), Utc(2026, 12, 12), Utc(2026, 12, 15), Utc(2026, 12, 27));
        dealEntities.Add((w6, w6v1.Quotation, new List<CrmQuotation> { w6v1.Quotation }, w6v1.Lines, new List<CrmQuotationApproval>(), new List<CrmQuotationEvidence> { new() { TenantId = tid, QuotationId = w6v1.Quotation.Id, Type = "SignedCopy", Reference = w6v1.Quotation.AcceptanceEvidenceRef!, RecordedByUserId = rahimUser.User.Id, RecordedAtUtc = Utc(2026, 12, 15, 10) } }));

        // Won at 30 Nov 2026 23:30 UTC == 1 Dec 2026 05:30 Asia/Dhaka; sent in November, accepted in December.
        var w7 = NewDeal("DEAL-2026-9007", hasan.Id, karim.Id, 30000m, Utc(2026, 11, 20), "Center table (Dhaka month boundary)");
        var w7v1 = BuildQuote(tid, w7.Id, 1, karimUser.User.Id, new[] { Line("CENTER-TABLE", 1) }, CrmConstants.QuotationStatuses.Accepted, CrmConstants.ApprovalStatuses.NotRequired, Utc(2026, 11, 22), Utc(2026, 11, 25), Utc(2026, 11, 30, 23, 30), Utc(2026, 12, 10));
        dealEntities.Add((w7, w7v1.Quotation, new List<CrmQuotation> { w7v1.Quotation }, w7v1.Lines, new List<CrmQuotationApproval>(), new List<CrmQuotationEvidence> { new() { TenantId = tid, QuotationId = w7v1.Quotation.Id, Type = "PhoneNote", Reference = w7v1.Quotation.AcceptanceEvidenceRef!, RecordedByUserId = karimUser.User.Id, RecordedAtUtc = Utc(2026, 12, 1, 6) } }));

        // Non-accepted quotations sent in December (11 more -> 18 total). Deal O1..O10.
        var o1 = NewDeal("DEAL-2026-9008", hasan.Id, rahim.Id, 9000m, Utc(2026, 12, 1), "Wooden chairs");
        var o1v1 = BuildQuote(tid, o1.Id, 1, rahimUser.User.Id, new[] { Line("CHAIR-WOOD", 2) }, CrmConstants.QuotationStatuses.Rejected, CrmConstants.ApprovalStatuses.NotRequired, Utc(2026, 12, 2), Utc(2026, 12, 3), rejectedAt: Utc(2026, 12, 4), rejectionNote: "Too expensive");
        dealEntities.Add((o1, null, new List<CrmQuotation> { o1v1.Quotation }, o1v1.Lines, new List<CrmQuotationApproval>(), new List<CrmQuotationEvidence>()));

        var o2 = NewDeal("DEAL-2026-9009", rahman.Id, rahim.Id, 18000m, Utc(2026, 11, 30), "Bookshelf");
        var o2v1 = BuildQuote(tid, o2.Id, 1, rahimUser.User.Id, new[] { Line("BOOKSHELF", 1) }, CrmConstants.QuotationStatuses.Expired, CrmConstants.ApprovalStatuses.NotRequired, Utc(2026, 11, 30, 9), Utc(2026, 12, 1), validUntil: Utc(2026, 12, 16), expiredAt: Utc(2026, 12, 16));
        dealEntities.Add((o2, null, new List<CrmQuotation> { o2v1.Quotation }, o2v1.Lines, new List<CrmQuotationApproval>(), new List<CrmQuotationEvidence>()));

        var o3 = NewDeal("DEAL-2026-9010", ctg.Id, karim.Id, 36000m, Utc(2026, 12, 2), "TV cabinet");
        var o3v1 = BuildQuote(tid, o3.Id, 1, karimUser.User.Id, new[] { Line("TV-CABINET", 1) }, CrmConstants.QuotationStatuses.Withdrawn, CrmConstants.ApprovalStatuses.NotRequired, Utc(2026, 12, 2), Utc(2026, 12, 3), validUntil: Utc(2026, 12, 18), withdrawnAt: Utc(2026, 12, 6), withdrawalReason: "Customer requested changes");
        dealEntities.Add((o3, null, new List<CrmQuotation> { o3v1.Quotation }, o3v1.Lines, new List<CrmQuotationApproval>(), new List<CrmQuotationEvidence>()));

        var l1 = NewDeal("DEAL-2026-9011", hasan.Id, rahim.Id, 22000m, Utc(2026, 12, 1), "Study desk (lost)");
        var l1v1 = BuildQuote(tid, l1.Id, 1, rahimUser.User.Id, new[] { Line("STUDY-DESK", 1) }, CrmConstants.QuotationStatuses.Withdrawn, CrmConstants.ApprovalStatuses.NotRequired, Utc(2026, 12, 2), Utc(2026, 12, 7), validUntil: Utc(2026, 12, 22), withdrawnAt: Utc(2026, 12, 8), withdrawalReason: "DealLost", withdrawnBy: rahimUser.User.Id);
        dealEntities.Add((l1, null, new List<CrmQuotation> { l1v1.Quotation }, l1v1.Lines, new List<CrmQuotationApproval>(), new List<CrmQuotationEvidence>()));

        var o4 = NewDeal("DEAL-2026-9012", hasan.Id, rahim.Id, 75000m, Utc(2026, 12, 16), "Open sofa + cushions pipeline");
        var o4v1 = BuildQuote(tid, o4.Id, 1, rahimUser.User.Id, new[] { Line("SOFA-3S", 1, 60000m), Line("CUSHION", 10) }, CrmConstants.QuotationStatuses.Sent, CrmConstants.ApprovalStatuses.NotRequired, Utc(2026, 12, 17), Utc(2026, 12, 18), validUntil: Utc(2027, 1, 2));
        dealEntities.Add((o4, null, new List<CrmQuotation> { o4v1.Quotation }, o4v1.Lines, new List<CrmQuotationApproval>(), new List<CrmQuotationEvidence>()));

        var o5 = NewDeal("DEAL-2026-9013", rahman.Id, karim.Id, 40000m, Utc(2026, 12, 16), "Wardrobe 3 door pipeline");
        var o5v1 = BuildQuote(tid, o5.Id, 1, karimUser.User.Id, new[] { Line("WARDROBE-3D", 1) }, CrmConstants.QuotationStatuses.Sent, CrmConstants.ApprovalStatuses.NotRequired, Utc(2026, 12, 16), Utc(2026, 12, 17), validUntil: Utc(2027, 1, 1));
        dealEntities.Add((o5, null, new List<CrmQuotation> { o5v1.Quotation }, o5v1.Lines, new List<CrmQuotationApproval>(), new List<CrmQuotationEvidence>()));

        var o6 = NewDeal("DEAL-2026-9014", ctg.Id, rahim.Id, 27000m, Utc(2026, 12, 5), "Expiring soon pipeline");
        var o6v1 = BuildQuote(tid, o6.Id, 1, rahimUser.User.Id, new[] { Line("BOOKSHELF", 1), Line("CHAIR-WOOD", 2) }, CrmConstants.QuotationStatuses.Sent, CrmConstants.ApprovalStatuses.NotRequired, Utc(2026, 12, 5), Utc(2026, 12, 6), validUntil: Utc(2026, 12, 21));
        dealEntities.Add((o6, null, new List<CrmQuotation> { o6v1.Quotation }, o6v1.Lines, new List<CrmQuotationApproval>(), new List<CrmQuotationEvidence>()));

        var o7 = NewDeal("DEAL-2026-9015", hasan.Id, rahim.Id, 52500m, Utc(2026, 12, 14), "Dining and chairs pipeline");
        var o7v1 = BuildQuote(tid, o7.Id, 1, rahimUser.User.Id, new[] { Line("DINING-TABLE", 1), Line("CHAIR-WOOD", 1) }, CrmConstants.QuotationStatuses.Sent, CrmConstants.ApprovalStatuses.NotRequired, Utc(2026, 12, 14), Utc(2026, 12, 15), validUntil: Utc(2026, 12, 30));
        dealEntities.Add((o7, null, new List<CrmQuotation> { o7v1.Quotation }, o7v1.Lines, new List<CrmQuotationApproval>(), new List<CrmQuotationEvidence>()));

        var o8 = NewDeal("DEAL-2026-9016", rahman.Id, rahim.Id, 65000m, Utc(2026, 12, 13), "New price sofa pipeline");
        var o8v1 = BuildQuote(tid, o8.Id, 1, rahimUser.User.Id, new[] { Line("SOFA-3S", 1, 65000m, 2) }, CrmConstants.QuotationStatuses.Sent, CrmConstants.ApprovalStatuses.NotRequired, Utc(2026, 12, 13), Utc(2026, 12, 14), validUntil: Utc(2026, 12, 29));
        dealEntities.Add((o8, null, new List<CrmQuotation> { o8v1.Quotation }, o8v1.Lines, new List<CrmQuotationApproval>(), new List<CrmQuotationEvidence>()));

        var o9 = NewDeal("DEAL-2026-9017", ctg.Id, karim.Id, 22000m, Utc(2026, 12, 12), "Study desk pipeline");
        var o9v1 = BuildQuote(tid, o9.Id, 1, karimUser.User.Id, new[] { Line("STUDY-DESK", 1) }, CrmConstants.QuotationStatuses.Sent, CrmConstants.ApprovalStatuses.NotRequired, Utc(2026, 12, 12), Utc(2026, 12, 13), validUntil: Utc(2026, 12, 28));
        dealEntities.Add((o9, null, new List<CrmQuotation> { o9v1.Quotation }, o9v1.Lines, new List<CrmQuotationApproval>(), new List<CrmQuotationEvidence>()));

        var o10 = NewDeal("DEAL-2026-9018", ctg.Id, rahim.Id, 12000m, Utc(2026, 12, 15), "Chairs and cushions pipeline");
        var o10v1 = BuildQuote(tid, o10.Id, 1, rahimUser.User.Id, new[] { Line("CHAIR-WOOD", 2), Line("CUSHION", 2) }, CrmConstants.QuotationStatuses.Sent, CrmConstants.ApprovalStatuses.NotRequired, Utc(2026, 12, 15), Utc(2026, 12, 16), validUntil: Utc(2026, 12, 31));
        dealEntities.Add((o10, null, new List<CrmQuotation> { o10v1.Quotation }, o10v1.Lines, new List<CrmQuotationApproval>(), new List<CrmQuotationEvidence>()));

        // Lost deals covering each controlled reason including Other text.
        var l2 = NewDeal("DEAL-2026-9019", rahman.Id, rahim.Id, 15000m, Utc(2026, 12, 7), "Competitor loss");
        var l2v1 = BuildQuote(tid, l2.Id, 1, rahimUser.User.Id, new[] { Line("CUSHION", 10) }, CrmConstants.QuotationStatuses.Cancelled, CrmConstants.ApprovalStatuses.NotRequired, Utc(2026, 12, 8), cancelledAt: Utc(2026, 12, 10), cancelReason: "DealLost");
        dealEntities.Add((l2, null, new List<CrmQuotation> { l2v1.Quotation }, l2v1.Lines, new List<CrmQuotationApproval>(), new List<CrmQuotationEvidence>()));

        var l3 = NewDeal("DEAL-2026-9020", ctg.Id, karim.Id, 30000m, Utc(2026, 12, 9), "Postponed project");
        var l3v1 = BuildQuote(tid, l3.Id, 1, karimUser.User.Id, new[] { Line("CENTER-TABLE", 1) }, CrmConstants.QuotationStatuses.Cancelled, CrmConstants.ApprovalStatuses.NotRequired, Utc(2026, 12, 10), cancelledAt: Utc(2026, 12, 12), cancelReason: "DealLost");
        dealEntities.Add((l3, null, new List<CrmQuotation> { l3v1.Quotation }, l3v1.Lines, new List<CrmQuotationApproval>(), new List<CrmQuotationEvidence>()));

        var l4 = NewDeal("DEAL-2026-9021", hasan.Id, karim.Id, 18000m, Utc(2026, 12, 11), "No response");
        var l4v1 = BuildQuote(tid, l4.Id, 1, karimUser.User.Id, new[] { Line("BOOKSHELF", 1) }, CrmConstants.QuotationStatuses.Cancelled, CrmConstants.ApprovalStatuses.NotRequired, Utc(2026, 12, 12), cancelledAt: Utc(2026, 12, 14), cancelReason: "DealLost");
        dealEntities.Add((l4, null, new List<CrmQuotation> { l4v1.Quotation }, l4v1.Lines, new List<CrmQuotationApproval>(), new List<CrmQuotationEvidence>()));

        var l5 = NewDeal("DEAL-2026-9022", ctg.Id, rahim.Id, 25000m, Utc(2026, 12, 13), "Bought locally");
        var l5v1 = BuildQuote(tid, l5.Id, 1, rahimUser.User.Id, new[] { Line("CHAIR-WOOD", 4) }, CrmConstants.QuotationStatuses.Cancelled, CrmConstants.ApprovalStatuses.NotRequired, Utc(2026, 12, 14), cancelledAt: Utc(2026, 12, 16), cancelReason: "DealLost");
        dealEntities.Add((l5, null, new List<CrmQuotation> { l5v1.Quotation }, l5v1.Lines, new List<CrmQuotationApproval>(), new List<CrmQuotationEvidence>()));

        // Draft and approval-state scenarios on Open deals.
        var o11 = NewDeal("DEAL-2026-9023", hasan.Id, rahim.Id, 80000m, Utc(2026, 12, 18), "Scenario 1 draft");
        var o11v1 = BuildQuote(tid, o11.Id, 1, rahimUser.User.Id, new[] { Line("SOFA-3S", 1, 60000m), Line("CUSHION", 2) }, CrmConstants.QuotationStatuses.Draft, CrmConstants.ApprovalStatuses.NotRequired, Utc(2026, 12, 18, 9));
        dealEntities.Add((o11, null, new List<CrmQuotation> { o11v1.Quotation }, o11v1.Lines, new List<CrmQuotationApproval>(), new List<CrmQuotationEvidence>()));

        var o12 = NewDeal("DEAL-2026-9024", rahman.Id, rahim.Id, 65000m, Utc(2026, 12, 18), "Scenario 2 price refresh draft");
        var o12v1 = BuildQuote(tid, o12.Id, 1, rahimUser.User.Id, new[] { Line("SOFA-3S", 1, 60000m) }, CrmConstants.QuotationStatuses.Draft, CrmConstants.ApprovalStatuses.NotRequired, Utc(2026, 12, 18, 10));
        dealEntities.Add((o12, null, new List<CrmQuotation> { o12v1.Quotation }, o12v1.Lines, new List<CrmQuotationApproval>(), new List<CrmQuotationEvidence>()));

        var o13 = NewDeal("DEAL-2026-9025", hasan.Id, rahim.Id, 100000m, Utc(2026, 12, 18), "Exact threshold 1,00,000 draft");
        var o13v1 = BuildQuote(tid, o13.Id, 1, rahimUser.User.Id, new[] { Line("SOFA-3S", 1, 60000m), Line("WARDROBE-3D", 1) }, CrmConstants.QuotationStatuses.Draft, CrmConstants.ApprovalStatuses.NotRequired, Utc(2026, 12, 18, 11));
        dealEntities.Add((o13, null, new List<CrmQuotation> { o13v1.Quotation }, o13v1.Lines, new List<CrmQuotationApproval>(), new List<CrmQuotationEvidence>()));

        var o14 = NewDeal("DEAL-2026-9026", rahman.Id, rahim.Id, 120000m, Utc(2026, 12, 18), "Pending 1,20,000 approval draft");
        var o14v1 = BuildQuote(tid, o14.Id, 1, rahimUser.User.Id, new[] { Line("SOFA-3S", 2, 60000m) }, CrmConstants.QuotationStatuses.Draft, CrmConstants.ApprovalStatuses.Pending, Utc(2026, 12, 18, 12));
        var o14Approval = new CrmQuotationApproval { TenantId = tid, QuotationId = o14v1.Quotation.Id, ContentHash = o14v1.Quotation.ContentHash!, RequestedByUserId = rahimUser.User.Id, RequestedAtUtc = Utc(2026, 12, 18, 12, 30), Decision = "Pending" };
        pendingApprovalQuote = o14v1.Quotation;
        dealEntities.Add((o14, null, new List<CrmQuotation> { o14v1.Quotation }, o14v1.Lines, new List<CrmQuotationApproval> { o14Approval }, new List<CrmQuotationEvidence>()));

        var o15 = NewDeal("DEAL-2026-9027", hasan.Id, rahim.Id, 120000m, Utc(2026, 12, 18), "Approved 1,20,000 draft");
        var o15v1 = BuildQuote(tid, o15.Id, 1, rahimUser.User.Id, new[] { Line("SOFA-3S", 2, 60000m) }, CrmConstants.QuotationStatuses.Draft, CrmConstants.ApprovalStatuses.Approved, Utc(2026, 12, 18, 13));
        dealEntities.Add((o15, null, new List<CrmQuotation> { o15v1.Quotation }, o15v1.Lines, new List<CrmQuotationApproval> { new() { TenantId = tid, QuotationId = o15v1.Quotation.Id, ContentHash = o15v1.Quotation.ContentHash!, RequestedByUserId = rahimUser.User.Id, RequestedAtUtc = Utc(2026, 12, 18, 13, 15), Decision = "Approved", DecidedByUserId = directorUser.User.Id, DecidedAtUtc = Utc(2026, 12, 18, 14), Comment = "Approved" } }, new List<CrmQuotationEvidence>()));

        var o16 = NewDeal("DEAL-2026-9028", ctg.Id, karim.Id, 120000m, Utc(2026, 12, 18), "Rejected 1,20,000 draft");
        var o16v1 = BuildQuote(tid, o16.Id, 1, karimUser.User.Id, new[] { Line("SOFA-3S", 2, 60000m) }, CrmConstants.QuotationStatuses.Draft, CrmConstants.ApprovalStatuses.Rejected, Utc(2026, 12, 18, 15));
        dealEntities.Add((o16, null, new List<CrmQuotation> { o16v1.Quotation }, o16v1.Lines, new List<CrmQuotationApproval> { new() { TenantId = tid, QuotationId = o16v1.Quotation.Id, ContentHash = o16v1.Quotation.ContentHash!, RequestedByUserId = karimUser.User.Id, RequestedAtUtc = Utc(2026, 12, 18, 15, 10), Decision = "Rejected", DecidedByUserId = directorUser.User.Id, DecidedAtUtc = Utc(2026, 12, 18, 15, 30), Comment = "Margin too low" } }, new List<CrmQuotationEvidence>()));

        var o17 = NewDeal("DEAL-2026-9029", rahman.Id, rahim.Id, 100001m, Utc(2026, 12, 18), "Above threshold 1,00,001 draft");
        var o17v1 = BuildQuote(tid, o17.Id, 1, rahimUser.User.Id, new[] { Line("CUSTOM-ODD", 1) }, CrmConstants.QuotationStatuses.Draft, CrmConstants.ApprovalStatuses.NotRequired, Utc(2026, 12, 18, 16));
        dealEntities.Add((o17, null, new List<CrmQuotation> { o17v1.Quotation }, o17v1.Lines, new List<CrmQuotationApproval>(), new List<CrmQuotationEvidence>()));

        var o18 = NewDeal("DEAL-2026-9030", hasan.Id, rahim.Id, 50000m, Utc(2026, 12, 18), "Empty draft (no lines)");
        var o18v1 = BuildQuote(tid, o18.Id, 1, rahimUser.User.Id, Array.Empty<LineSpec>(), CrmConstants.QuotationStatuses.Draft, CrmConstants.ApprovalStatuses.NotRequired, Utc(2026, 12, 18, 17));
        dealEntities.Add((o18, null, new List<CrmQuotation> { o18v1.Quotation }, o18v1.Lines, new List<CrmQuotationApproval>(), new List<CrmQuotationEvidence>()));

        var o19 = NewDeal("DEAL-2026-9031", hasan.Id, karim.Id, 12000m, Utc(2026, 12, 18), "Removed price-list product warning draft");
        var o19v1 = BuildQuote(tid, o19.Id, 1, karimUser.User.Id, new[] { Line("DISCONTINUED-ITEM", 1) }, CrmConstants.QuotationStatuses.Draft, CrmConstants.ApprovalStatuses.NotRequired, Utc(2026, 12, 18, 18));
        dealEntities.Add((o19, null, new List<CrmQuotation> { o19v1.Quotation }, o19v1.Lines, new List<CrmQuotationApproval>(), new List<CrmQuotationEvidence>()));

        var o21 = NewDeal("DEAL-2026-9032", hasan.Id, former.Id, 40000m, Utc(2026, 12, 10), "Inactive owner — needs reassignment");
        var o21v1 = BuildQuote(tid, o21.Id, 1, rahimUser.User.Id, new[] { Line("WARDROBE-3D", 1) }, CrmConstants.QuotationStatuses.Draft, CrmConstants.ApprovalStatuses.NotRequired, Utc(2026, 12, 10, 11));
        dealEntities.Add((o21, null, new List<CrmQuotation> { o21v1.Quotation }, o21v1.Lines, new List<CrmQuotationApproval>(), new List<CrmQuotationEvidence>()));

        var wonAt = new Dictionary<Guid, (DateTime WonAt, string? LostReason, string? LostText, DateTime? LostAt)>
        {
            [w1.Id] = (Utc(2026, 12, 5, 10), null, null, null),
            [w2.Id] = (Utc(2026, 12, 7, 10), null, null, null),
            [w3.Id] = (Utc(2026, 12, 9, 10), null, null, null),
            [w4.Id] = (Utc(2026, 12, 11, 10), null, null, null),
            [w5.Id] = (Utc(2026, 12, 13, 10), null, null, null),
            [w6.Id] = (Utc(2026, 12, 15, 10), null, null, null),
            [w7.Id] = (Utc(2026, 11, 30, 23, 30), null, null, null),
            [l1.Id] = (default, "PriceTooHigh", null, Utc(2026, 12, 8, 12)),
            [l2.Id] = (default, "CustomerChoseCompetitor", null, Utc(2026, 12, 10, 12)),
            [l3.Id] = (default, "ProjectPostponed", null, Utc(2026, 12, 12, 12)),
            [l4.Id] = (default, "NoResponse", null, Utc(2026, 12, 14, 12)),
            [l5.Id] = (default, "Other", "Customer bought from local market", Utc(2026, 12, 16, 12))
        };

        foreach (var (deal, accepted, _, _, _, _) in dealEntities)
        {
            await _deals.AddAsync(deal, ct);
        }
        await _uow.SaveChangesAsync(ct);
        counts["deals"] = dealEntities.Count;

        var allQuotes = new List<CrmQuotation>();
        var allLines = new List<CrmQuotationLine>();
        var allApprovals = new List<CrmQuotationApproval>();
        var allEvidence = new List<CrmQuotationEvidence>();
        foreach (var entry in dealEntities)
        {
            allQuotes.AddRange(entry.Quotes); allLines.AddRange(entry.Lines);
            allApprovals.AddRange(entry.Approvals); allEvidence.AddRange(entry.Evidence);
        }
        foreach (var q in allQuotes) await _quotations.AddAsync(q, ct);
        await _uow.SaveChangesAsync(ct);
        foreach (var l in allLines) await _quotations.AddLineAsync(l, ct);
        foreach (var a in allApprovals) await _quotations.AddApprovalAsync(a, ct);
        foreach (var e in allEvidence) await _quotations.AddEvidenceAsync(e, ct);
        await _uow.SaveChangesAsync(ct);
        foreach (var entry in dealEntities)
        {
            if (!wonAt.TryGetValue(entry.Deal.Id, out var meta)) continue;
            if (entry.AcceptedQuote is not null)
            {
                entry.Deal.Stage = CrmConstants.DealStages.Won; entry.Deal.WonAtUtc = meta.WonAt; entry.Deal.WonQuotationId = entry.AcceptedQuote.Id; entry.Deal.UpdatedAtUtc = meta.WonAt;
            }
            else if (meta.LostAt.HasValue)
            {
                entry.Deal.Stage = CrmConstants.DealStages.Lost; entry.Deal.LostAtUtc = meta.LostAt;
                entry.Deal.LostByUserId = entry.Deal.OwnerSalespersonId == karim.Id ? karimUser.User.Id : rahimUser.User.Id;
                entry.Deal.LostReasonCode = meta.LostReason; entry.Deal.LostReasonText = meta.LostText; entry.Deal.UpdatedAtUtc = meta.LostAt.Value;
            }
        }
        foreach (var deal in dealEntities.Select(x => x.Deal)) await _deals.UpdateAsync(deal, ct);
        await _uow.SaveChangesAsync(ct);
        counts["quotations"] = allQuotes.Count; counts["lines"] = allLines.Count; counts["approvals"] = allApprovals.Count; counts["evidence"] = allEvidence.Count;

        // Seed a queued approval notification/email for the pending 1,20,000 approval.
        var pendingDeal = dealEntities.First(x => x.Deal.Id == pendingApprovalQuote.DealId).Deal;
        await _notifications.AddAsync(new NotificationMessage
        {
            TenantId = tid,
            RecipientUserId = directorUser.User.Id,
            TemplateKey = "CrmApprovalRequested",
            Locale = "en",
            TemplateVersion = 1,
            Title = "CRM approval requested",
            Body = $"Quotation {pendingDeal.DealNumber}-v1 for {CrmCurrencyFormatter.FormatLakh(pendingApprovalQuote.TotalAmount)} awaits approval.",
            LinkUrl = $"/crm/deals/{pendingDeal.Id}/quotations/{pendingApprovalQuote.Id}",
            Status = "Unread",
            CreatedAtUtc = Utc(2026, 12, 18, 12, 31)
        }, ct);
        await _communication.EnqueueLocalizedAsync(tid, directorUser.User.Email, directorUser.User.DisplayName, "en", "CrmApprovalRequested",
            new Dictionary<string, string> { ["name"] = directorUser.User.DisplayName, ["tenant"] = tenant.Name, ["deal"] = pendingDeal.DealNumber, ["quote"] = $"{pendingDeal.DealNumber}-v1", ["amount"] = CrmCurrencyFormatter.FormatLakh(pendingApprovalQuote.TotalAmount) },
            "acme-approval-request-pending", rahimUser.User.Id, priority: 5, deferSave: true, ct: ct);
        await _uow.SaveChangesAsync(ct);

        // Audit key events.
        foreach (var entry in dealEntities)
        {
            await _audit.AppendAsync(tid, "crm.deal.create", "CrmDeal", entry.Deal.Id.ToString(), details: new { entry.Deal.DealNumber, entry.Deal.CustomerId, entry.Deal.OwnerSalespersonId, entry.Deal.ExpectedAmount }, actorUserId: entry.Deal.OwnerSalespersonId == karim.Id ? karimUser.User.Id : rahimUser.User.Id, ct: ct);
            foreach (var q in entry.Quotes)
                await _audit.AppendAsync(tid, "crm.quotation.seed", "CrmQuotation", q.Id.ToString(), details: new { q.DealId, q.VersionNumber, q.Status, q.ApprovalStatus, q.TotalAmount }, actorUserId: q.CreatedByUserId, ct: ct);
            if (entry.AcceptedQuote is not null)
            {
                await _audit.AppendAsync(tid, "crm.quotation.accept", "CrmQuotation", entry.AcceptedQuote.Id.ToString(), details: new { entry.AcceptedQuote.ContentHash, entry.AcceptedQuote.TotalAmount, evidenceReference = entry.AcceptedQuote.AcceptanceEvidenceRef, channel = entry.AcceptedQuote.AcceptanceChannel }, actorUserId: entry.Deal.OwnerSalespersonId == karim.Id ? karimUser.User.Id : rahimUser.User.Id, ct: ct);
                await _audit.AppendAsync(tid, "crm.deal.won", "CrmDeal", entry.Deal.Id.ToString(), details: new { quotationId = entry.AcceptedQuote.Id, entry.AcceptedQuote.TotalAmount, entry.Deal.ExpectedAmount }, actorUserId: entry.Deal.OwnerSalespersonId == karim.Id ? karimUser.User.Id : rahimUser.User.Id, ct: ct);
            }
            else if (entry.Deal.Stage == CrmConstants.DealStages.Lost)
                await _audit.AppendAsync(tid, "crm.deal.lost", "CrmDeal", entry.Deal.Id.ToString(), details: new { entry.Deal.LostReasonCode, entry.Deal.LostReasonText, entry.Deal.LostAtUtc }, actorUserId: entry.Deal.LostByUserId, ct: ct);
        }

        // Ensure approval-related reference counts for smoke checks.
        counts["auditEvents"] = dealEntities.Count * 2;
        await SaveMarkerAsync(tid, "AcmeScenario", counts, ct);
        return new CrmDemoSeedResult("AcmeScenario", tid, false, counts, new Dictionary<string, int>());
    }

    private async Task<CrmDemoSeedResult> SeedBulkVolumeAsync(Tenant tenant, CancellationToken ct)
    {
        var tid = tenant.Id;
        var counts = new Dictionary<string, int> { ["customers"] = 0, ["products"] = 0, ["priceLists"] = 0, ["priceListItems"] = 0, ["salespeople"] = 0, ["deals"] = 0, ["quotations"] = 0, ["lines"] = 0, ["approvals"] = 0, ["evidence"] = 0, ["auditEvents"] = 0 };
        const int customerCount = 100, productCount = 50, dealCount = 500, quoteCount = 900;
        var salesCount = 20;
        await EnsureCapacityAsync(tid, salesCount + 2, ct);
        var rng = new Random(20261219);
        var now = _clock.UtcNow;
        var password = _configuration["Seed:DemoPassword"] ?? _configuration["Crm:DemoData:Password"];

        var salespeople = new List<(CrmSalesperson Sp, User User)>();
        for (var i = 1; i <= salesCount; i++)
        {
            var u = await EnsureUserAsync(tenant, $"bulk.sales{i:D2}", $"Bulk Sales {i:D2}", CrmConstants.RoleCodes.Salesperson, i != salesCount, ct);
            var sp = await EnsureSalespersonAsync(tenant, $"SP-BLK-{i:D2}", $"Bulk Sales {i:D2}", u.User, u.Membership, i != salesCount, ct);
            salespeople.Add((sp, u.User));
        }
        var director = await EnsureUserAsync(tenant, "bulk.director", "Bulk Sales Director", CrmConstants.RoleCodes.SalesDirector, true, ct);
        await EnsureSalespersonAsync(tenant, "SP-BLK-DIR", "Bulk Sales Director", director.User, director.Membership, true, ct);
        var admin = await EnsureUserAsync(tenant, "bulk.admin", "Bulk CRM Admin", CrmConstants.RoleCodes.Admin, true, ct);
        await EnsureSalespersonAsync(tenant, "SP-BLK-ADM", "Bulk CRM Admin", admin.User, admin.Membership, true, ct);
        counts["salespeople"] = salespeople.Count + 2;

        var customers = new List<CrmCustomer>();
        for (var i = 1; i <= customerCount; i++)
        {
            var active = i % 5 != 0;
            var c = await EnsureCustomerAsync(tid, $"BLK-CUST-{i:D3}", $"Bulk Customer {i:D3}", $"Contact {i:D3}", $"bulk.customer{i:D3}@example.test", $"+88017{i:D8}", i % 3 == 0 ? "Dhaka" : (i % 3 == 1 ? "Chattogram" : "Khulna"), active, ct);
            customers.Add(c);
        }
        counts["customers"] = customerCount;

        var products = new List<CrmProduct>();
        for (var i = 1; i <= productCount; i++)
            products.Add(await EnsureProductAsync(tid, $"BLK-PROD-{i:D2}", $"Bulk Product {i:D2}", ct));
        counts["products"] = productCount;
        await _uow.SaveChangesAsync(ct);

        var priceList = await EnsurePriceListAsync(tid, "BLK-2026", "Bulk Demo Price List 2026", ct);
        await _uow.SaveChangesAsync(ct);
        for (var version = 1; version <= 4; version++)
            for (var p = 1; p <= productCount; p++)
                await EnsurePriceListItemAsync(tid, priceList.Id, version, products[p - 1].Id, 1000m + p * 100m + version * 250m, true, ct);
        await _uow.SaveChangesAsync(ct);
        counts["priceLists"] = 1; counts["priceListItems"] = 4 * productCount;

        var deals = new List<CrmDeal>();
        for (var i = 1; i <= dealCount; i++)
        {
            var createdAt = i % 5 == 0 ? now.AddDays(-2) : Utc(2026, 7 + (i % 5), 1 + (i % 27));
            var owner = salespeople[(i - 1) % salespeople.Count].Sp;
            if (i == dealCount) owner = salespeople[^1].Sp; // inactive owner => needs reassignment
            var customer = i % 10 == 0 ? customers.First(c => !c.IsActive) : customers[(i - 1) % customers.Count];
            var stage = i <= 160 ? CrmConstants.DealStages.Won : (i <= 300 ? CrmConstants.DealStages.Lost : CrmConstants.DealStages.Open);
            var deal = new CrmDeal
            {
                TenantId = tid,
                DealNumber = $"BLK-2026-{i:D4}",
                CustomerId = customer.Id,
                OwnerSalespersonId = owner.Id,
                ExpectedAmount = 20000m + rng.Next(5, 200) * 1000m,
                Stage = CrmConstants.DealStages.Open,
                Title = $"Bulk Deal {i:D4}",
                CreatedAtUtc = createdAt,
                UpdatedAtUtc = createdAt
            };
            deals.Add(deal);
            await _deals.AddAsync(deal, ct);
        }
        await _uow.SaveChangesAsync(ct);
        counts["deals"] = dealCount;

        var quotes = new List<CrmQuotation>();
        var lines = new List<CrmQuotationLine>();
        var approvals = new List<CrmQuotationApproval>();
        var evidence = new List<CrmQuotationEvidence>();
        var quoteIndex = 0;
        var dealOutcomes = new Dictionary<Guid, (string Stage, DateTime? WonAt, Guid? WonQuoteId, DateTime? LostAt, string? LostReason, string? LostText, Guid ActorUserId)>();

        CrmQuotation AddGeneratedQuote(CrmDeal deal, int version, string status, string approvalStatus, DateTime createdAt, DateTime? sentAt, DateTime? acceptedAt, DateTime? validUntil, int lineCount, decimal? fixedTotal = null, string? cancelReason = null, string? withdrawalReason = null, string? rejectNote = null)
        {
            quoteIndex++;
            var creator = salespeople.First(s => s.Sp.Id == deal.OwnerSalespersonId).User.Id;
            var specs = new List<LineSpec>();
            for (var l = 0; l < lineCount; l++)
            {
                var pIdx = (quoteIndex + l * 7) % productCount;
                var p = products[pIdx];
                var versionUsed = 1 + (quoteIndex % 4);
                var price = 1000m + (pIdx + 1) * 100m + versionUsed * 250m;
                var qty = 1 + ((quoteIndex + l) % 3);
                specs.Add(new LineSpec(p.Id, p.Code, p.Name, priceList.Id, versionUsed, price, qty));
            }
            var (quote, quoteLines) = BuildQuote(tid, deal.Id, version, creator, specs, status, approvalStatus, createdAt,
                sentAt, acceptedAt, validUntil, rejectedAt: rejectNote is null ? null : createdAt.AddDays(1), rejectionNote: rejectNote,
                withdrawnAt: withdrawalReason is null ? null : createdAt.AddDays(2), withdrawalReason: withdrawalReason,
                cancelledAt: cancelReason is null ? null : createdAt.AddDays(2), cancelReason: cancelReason);
            quotes.Add(quote); lines.AddRange(quoteLines);
            return quote;
        }

        // 160 Won deals: 1 accepted primary + secondary quote on 60.
        for (var i = 0; i < 160; i++)
        {
            var deal = deals[i];
            var month = 7 + (i % 5);
            var day = 3 + (i % 24);
            var sentAt = Utc(2026, month, day, 6);
            var acceptedAt = Utc(2026, month, Math.Min(28, day + 2), 9);
            var primary = AddGeneratedQuote(deal, 1, CrmConstants.QuotationStatuses.Accepted, CrmConstants.ApprovalStatuses.NotRequired, sentAt.AddHours(-3), sentAt, acceptedAt, sentAt.AddDays(15), i < 700 % 900 ? 3 : 2);
            dealOutcomes[deal.Id] = (CrmConstants.DealStages.Won, acceptedAt, primary.Id, null, null, null, primary.CreatedByUserId ?? director.User.Id);
            if (i < 100)
                evidence.Add(new CrmQuotationEvidence { TenantId = tid, QuotationId = primary.Id, Type = i % 3 == 0 ? "SignedCopy" : (i % 3 == 1 ? "Email" : "PhoneNote"), Reference = $"BLK-EVID-{i:D4}", RecordedByUserId = primary.CreatedByUserId ?? primary.SentByUserId ?? actorFallback(director), RecordedAtUtc = acceptedAt });
            if (i < 60)
            {
                var secondary = AddGeneratedQuote(deal, 2, i % 2 == 0 ? CrmConstants.QuotationStatuses.Rejected : CrmConstants.QuotationStatuses.Cancelled, CrmConstants.ApprovalStatuses.NotRequired, sentAt.AddHours(-5),
                    sentAt.AddHours(-4), null, sentAt.AddDays(15), 3, cancelReason: i % 2 == 0 ? null : CrmConstants.CancelReasons.AcceptedOtherVersion, rejectNote: i % 2 == 0 ? "Revised offer needed" : null);
            }
            if (i < 40)
            {
                var approvalStatus = i % 3 == 0 ? CrmConstants.ApprovalStatuses.Approved : (i % 3 == 1 ? CrmConstants.ApprovalStatuses.Pending : CrmConstants.ApprovalStatuses.Rejected);
                var draftApproval = AddGeneratedQuote(deal, 3, CrmConstants.QuotationStatuses.Draft, approvalStatus, sentAt.AddHours(-8), null, null, null, 3);
                approvals.Add(new CrmQuotationApproval
                {
                    TenantId = tid,
                    QuotationId = draftApproval.Id,
                    ContentHash = draftApproval.ContentHash!,
                    RequestedByUserId = draftApproval.CreatedByUserId ?? director.User.Id,
                    RequestedAtUtc = sentAt.AddHours(-7),
                    Decision = approvalStatus == CrmConstants.ApprovalStatuses.Approved ? "Approved" : (approvalStatus == CrmConstants.ApprovalStatuses.Pending ? "Pending" : "Rejected"),
                    DecidedByUserId = approvalStatus == CrmConstants.ApprovalStatuses.Pending ? null : director.User.Id,
                    DecidedAtUtc = approvalStatus == CrmConstants.ApprovalStatuses.Pending ? null : sentAt.AddHours(-6),
                    Comment = approvalStatus == CrmConstants.ApprovalStatuses.Rejected ? "Rejected by bulk scenario" : null
                });
            }
        }

        // 140 Lost deals.
        for (var i = 160; i < 300; i++)
        {
            var deal = deals[i];
            var month = 7 + (i % 5);
            var day = 2 + (i % 25);
            var lostAt = Utc(2026, month, day, 15);
            var reasonIndex = i % 5;
            var lostActor = salespeople.First(s => s.Sp.Id == deal.OwnerSalespersonId).User.Id;
            var lostReason = CrmConstants.LostReasons[reasonIndex];
            var lostText = lostReason == "Other" ? "Bulk scenario customer chose alternative" : null;
            dealOutcomes[deal.Id] = (CrmConstants.DealStages.Lost, null, null, lostAt, lostReason, lostText, lostActor);
            if (i % 2 == 0)
            {
                AddGeneratedQuote(deal, 1, CrmConstants.QuotationStatuses.Withdrawn, CrmConstants.ApprovalStatuses.NotRequired, Utc(2026, month, Math.Max(1, day - 3)), Utc(2026, month, Math.Max(1, day - 1)), null, Utc(2026, month, Math.Min(DateTime.DaysInMonth(2026, month), day + 12)), 3, withdrawalReason: "DealLost");
            }
            else
            {
                var draft = AddGeneratedQuote(deal, 1, CrmConstants.QuotationStatuses.Cancelled, CrmConstants.ApprovalStatuses.NotRequired, Utc(2026, month, Math.Max(1, day - 2)), null, null, null, 3, cancelReason: "DealLost");
            }
        }

        // Remaining quotes for Open deals to reach 900 total (300 already generated).
        // We generated 160 + 60 + 40 + 140 = 400 quotes so far; need 500 more across 200 open deals.
        var openDeals = deals.Skip(300).ToList();
        var openQuoteCursor = 0;
        var generatedOpen = 0;
        while (quoteIndex < quoteCount)
        {
            var deal = openDeals[openQuoteCursor % openDeals.Count];
            openQuoteCursor++;
            var version = (generatedOpen / openDeals.Count) + 1;
            var seq = quoteIndex % 10;
            string status, approvalStatus = CrmConstants.ApprovalStatuses.NotRequired;
            DateTime? sentAt = null, acceptedAt = null, validUntil = null, expiredAt = null, withdrawnAt = null, cancelledAt = null, rejectedAt = null;
            string? cancelReason = null, withdrawReason = null, rejectNote = null;
            DateTime createdAt;
            if (generatedOpen < 120)
            {
                createdAt = Utc(2026, 7 + (generatedOpen % 5), 2 + (generatedOpen % 25));
                status = CrmConstants.QuotationStatuses.Rejected; sentAt = createdAt.AddHours(2); rejectedAt = createdAt.AddDays(1); rejectNote = "Bulk rejected";
                approvalStatus = CrmConstants.ApprovalStatuses.NotRequired;
            }
            else if (generatedOpen < 260)
            {
                createdAt = Utc(2026, 7 + (generatedOpen % 5), 3 + (generatedOpen % 25));
                status = CrmConstants.QuotationStatuses.Expired; sentAt = createdAt.AddHours(2); validUntil = sentAt.Value.AddDays(15); expiredAt = validUntil;
            }
            else if (generatedOpen < 380)
            {
                createdAt = Utc(2026, 8 + (generatedOpen % 4), 4 + (generatedOpen % 24));
                status = CrmConstants.QuotationStatuses.Withdrawn; sentAt = createdAt.AddHours(2); validUntil = sentAt.Value.AddDays(15); withdrawnAt = createdAt.AddDays(1); withdrawReason = "Bulk withdrawn";
            }
            else if (generatedOpen < 460)
            {
                createdAt = Utc(2026, 9 + (generatedOpen % 3), 5 + (generatedOpen % 23));
                status = CrmConstants.QuotationStatuses.Cancelled; sentAt = createdAt.AddHours(2); validUntil = sentAt.Value.AddDays(15); cancelledAt = createdAt.AddDays(1); cancelReason = CrmConstants.CancelReasons.AcceptedOtherVersion;
            }
            else if (generatedOpen < 500)
            {
                createdAt = now.AddDays(-13);
                status = CrmConstants.QuotationStatuses.Sent; sentAt = now.AddDays(-13); validUntil = now.AddDays(2);
            }
            else
            {
                createdAt = now.AddDays(-2);
                status = CrmConstants.QuotationStatuses.Sent; sentAt = now.AddDays(-1); validUntil = now.AddDays(14);
            }
            if (generatedOpen < 380 && generatedOpen >= 120 && generatedOpen % 9 == 0) createdAt = now.AddDays(-10);
            var lineCount = quotes.Count < 700 ? 3 : 2;
            var q = AddGeneratedQuote(deal, version, status, approvalStatus, createdAt, sentAt, acceptedAt, validUntil, lineCount, cancelReason: cancelReason, withdrawalReason: withdrawReason, rejectNote: rejectNote);
            if (status == CrmConstants.QuotationStatuses.Expired) q.ExpiredAtUtc = expiredAt;
            if (status == CrmConstants.QuotationStatuses.Cancelled) q.CancelledAtUtc = cancelledAt;
            if (status == CrmConstants.QuotationStatuses.Withdrawn) q.WithdrawnAtUtc = withdrawnAt;
            if (generatedOpen >= 460 && generatedOpen < 500) q.Status = status;
            if (generatedOpen >= 500) { q.Status = CrmConstants.QuotationStatuses.Draft; q.ApprovalStatus = generatedOpen % 2 == 0 ? CrmConstants.ApprovalStatuses.Pending : CrmConstants.ApprovalStatuses.NotRequired; q.SentAtUtc = null; q.SentByUserId = null; q.ValidUntilUtc = null; }
            generatedOpen++;
        }

        // Ensure one current pending approval and expiring-soon quotes exist.
        var currentPending = quotes.Where(q => q.Status == CrmConstants.QuotationStatuses.Draft && q.ApprovalStatus == CrmConstants.ApprovalStatuses.Pending).Take(12).ToList();
        foreach (var q in currentPending)
            approvals.Add(new CrmQuotationApproval { TenantId = tid, QuotationId = q.Id, ContentHash = q.ContentHash!, RequestedByUserId = q.CreatedByUserId ?? director.User.Id, RequestedAtUtc = now.AddHours(-5), Decision = "Pending" });
        var additionalApprovals = 150 - approvals.Count;
        foreach (var q in quotes.Where(q => q.Status == CrmConstants.QuotationStatuses.Accepted).Take(Math.Max(0, additionalApprovals)))
            approvals.Add(new CrmQuotationApproval { TenantId = tid, QuotationId = q.Id, ContentHash = q.ContentHash!, RequestedByUserId = q.CreatedByUserId ?? director.User.Id, RequestedAtUtc = (q.SentAtUtc ?? now).AddHours(-2), Decision = "Approved", DecidedByUserId = director.User.Id, DecidedAtUtc = (q.SentAtUtc ?? now).AddMinutes(-30), Comment = "Bulk approved" });

        foreach (var q in quotes) await _quotations.AddAsync(q, ct);
        await _uow.SaveChangesAsync(ct);
        foreach (var l in lines) await _quotations.AddLineAsync(l, ct);
        foreach (var a in approvals) await _quotations.AddApprovalAsync(a, ct);
        foreach (var e in evidence) await _quotations.AddEvidenceAsync(e, ct);
        await _uow.SaveChangesAsync(ct);
        foreach (var d in deals)
        {
            if (!dealOutcomes.TryGetValue(d.Id, out var outcome)) continue;
            d.Stage = outcome.Stage;
            if (outcome.Stage == CrmConstants.DealStages.Won)
            {
                d.WonAtUtc = outcome.WonAt; d.WonQuotationId = outcome.WonQuoteId; d.UpdatedAtUtc = outcome.WonAt ?? d.UpdatedAtUtc;
            }
            else
            {
                d.LostAtUtc = outcome.LostAt; d.LostByUserId = outcome.ActorUserId; d.LostReasonCode = outcome.LostReason;
                d.LostReasonText = outcome.LostText; d.UpdatedAtUtc = outcome.LostAt ?? d.UpdatedAtUtc;
            }
            await _deals.UpdateAsync(d, ct);
        }
        await _uow.SaveChangesAsync(ct);
        counts["quotations"] = quotes.Count; counts["lines"] = lines.Count; counts["approvals"] = approvals.Count; counts["evidence"] = evidence.Count;

        var auditCount = 0;
        foreach (var d in deals)
        {
            await _audit.AppendAsync(tid, "crm.deal.create", "CrmDeal", d.Id.ToString(), details: new { d.DealNumber, d.CustomerId, d.OwnerSalespersonId, d.ExpectedAmount }, actorUserId: director.User.Id, ct: ct);
            auditCount++;
        }
        foreach (var q in quotes.Where((_, idx) => idx % 3 == 0))
        {
            await _audit.AppendAsync(tid, "crm.quotation.seed", "CrmQuotation", q.Id.ToString(), details: new { q.DealId, q.VersionNumber, q.Status, q.TotalAmount }, actorUserId: q.CreatedByUserId, ct: ct);
            auditCount++;
        }
        foreach (var d in deals.Where(d => d.Stage == CrmConstants.DealStages.Won))
        {
            await _audit.AppendAsync(tid, "crm.deal.won", "CrmDeal", d.Id.ToString(), details: new { d.WonQuotationId, d.WonAtUtc }, actorUserId: director.User.Id, ct: ct);
            auditCount++;
        }
        counts["auditEvents"] = auditCount;

        await SaveMarkerAsync(tid, "BulkVolume", counts, ct);
        return new CrmDemoSeedResult("BulkVolume", tid, false, counts, new Dictionary<string, int>());
    }

    private static Guid actorFallback((User User, TenantMembership Membership) user) => user.User.Id;
}
