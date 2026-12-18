using System.Globalization;
using System.Text.RegularExpressions;
using Erp.Application;
using Erp.Domain.Entities;
using Erp.Modules.Crm.Application;

namespace Erp.Modules.Crm.Infrastructure;

public abstract class CrmImportHandlerBase : IBulkImportTypeHandler
{
    protected readonly ICrmCustomerRepository Customers;
    protected readonly ICrmProductRepository Products;
    protected readonly ICrmPriceListRepository PriceLists;
    protected readonly ICrmSalespersonRepository Salespeople;
    protected readonly IUserRepository Users;
    protected readonly ITenantMembershipRepository Memberships;

    private static readonly Dictionary<string, string> BnHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        ["code"] = "কোড",
        ["name"] = "নাম",
        ["contactName"] = "যোগাযোগের নাম",
        ["email"] = "ইমেইল",
        ["phone"] = "ফোন",
        ["city"] = "শহর",
        ["address"] = "ঠিকানা",
        ["isActive"] = "সক্রিয়",
        ["priceListCode"] = "মূল্যতালিকা কোড",
        ["productCode"] = "পণ্য কোড",
        ["version"] = "সংস্করণ",
        ["unitPrice"] = "একক মূল্য",
        ["displayName"] = "প্রদর্শিত নাম",
        ["employeeReference"] = "কর্মচারী রেফারেন্স",
        ["userId"] = "ব্যবহারকারী আইডি",
        ["membershipId"] = "সদস্যপদ আইডি"
    };

    protected CrmImportHandlerBase(ICrmCustomerRepository customers, ICrmProductRepository products, ICrmPriceListRepository priceLists,
        ICrmSalespersonRepository salespeople, IUserRepository users, ITenantMembershipRepository memberships)
    {
        Customers = customers; Products = products; PriceLists = priceLists; Salespeople = salespeople; Users = users; Memberships = memberships;
    }

    public abstract string ImportType { get; }
    public abstract Task<List<ImportRowError>> ValidateRowAsync(Guid tenantId, Dictionary<string, string> row, int rowNumber, CancellationToken ct = default);
    public abstract Task CommitRowAsync(Guid tenantId, Dictionary<string, string> row, Guid? actorUserId, CancellationToken ct = default);
    public abstract IReadOnlyList<IReadOnlyList<string>> GetTemplateRows(string locale);

    protected static string Get(Dictionary<string, string> row, string key)
    {
        if (row.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)) return value.Trim();
        if (BnHeaders.TryGetValue(key, out var bn) && row.TryGetValue(bn, out var localized) && !string.IsNullOrWhiteSpace(localized))
            return localized.Trim();
        return string.Empty;
    }

    protected static string Header(string locale, string key) => locale == "bn-BD" ? BnHeaders[key] : key;

    protected static bool TryBool(string value, bool fallback, out bool result)
    {
        if (string.IsNullOrWhiteSpace(value)) { result = fallback; return true; }
        if (bool.TryParse(value, out result)) return true;
        if (value is "1" or "yes" or "Y" or "হ্যাঁ") { result = true; return true; }
        if (value is "0" or "no" or "N" or "না") { result = false; return true; }
        result = fallback; return false;
    }
}

public sealed class CrmCustomerImportHandler : CrmImportHandlerBase
{
    public CrmCustomerImportHandler(ICrmCustomerRepository customers, ICrmProductRepository products, ICrmPriceListRepository priceLists,
        ICrmSalespersonRepository salespeople, IUserRepository users, ITenantMembershipRepository memberships)
        : base(customers, products, priceLists, salespeople, users, memberships) { }
    public override string ImportType => "crm-customers";

    public override Task<List<ImportRowError>> ValidateRowAsync(Guid tenantId, Dictionary<string, string> row, int rowNumber, CancellationToken ct = default)
    {
        var errors = new List<ImportRowError>();
        var code = Get(row, "code"); var name = Get(row, "name"); var email = Get(row, "email"); var isActive = Get(row, "isActive");
        if (string.IsNullOrWhiteSpace(code)) errors.Add(new ImportRowError(rowNumber, "code", "code", "VALIDATION_REQUIRED", "VALIDATION_REQUIRED"));
        if (string.IsNullOrWhiteSpace(name)) errors.Add(new ImportRowError(rowNumber, "name", "name", "VALIDATION_REQUIRED", "VALIDATION_REQUIRED"));
        if (!string.IsNullOrWhiteSpace(email) && !Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            errors.Add(new ImportRowError(rowNumber, "email", "email", "INVALID_EMAIL", "INVALID_EMAIL"));
        if (!TryBool(isActive, true, out _))
            errors.Add(new ImportRowError(rowNumber, "isActive", "isActive", "VALIDATION_FAILED", "VALIDATION_FAILED"));
        return Task.FromResult(errors);
    }

    public override async Task CommitRowAsync(Guid tenantId, Dictionary<string, string> row, Guid? actorUserId, CancellationToken ct = default)
    {
        var code = Get(row, "code"); var name = Get(row, "name");
        if (await Customers.GetByCodeAsync(tenantId, code, ct) is not null) return;
        var email = Get(row, "email");
        if (email.Length > 0 && await Customers.ListAsync(tenantId, email, true, ct) is { Count: > 0 } existing && existing.Any(c => string.Equals(c.Email, email, StringComparison.OrdinalIgnoreCase))) return;
        var now = DateTime.UtcNow;
        await Customers.AddAsync(new CrmCustomer
        {
            TenantId = tenantId,
            Code = code,
            Name = name,
            ContactName = NullIfEmpty(Get(row, "contactName")),
            Email = NullIfEmpty(email),
            Phone = NullIfEmpty(Get(row, "phone")),
            City = NullIfEmpty(Get(row, "city")),
            Address = NullIfEmpty(Get(row, "address")),
            IsActive = TryBool(Get(row, "isActive"), true, out var active) ? active : true,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        }, ct);
    }

    private static string? NullIfEmpty(string value) => string.IsNullOrWhiteSpace(value) ? null : value;

    public override IReadOnlyList<IReadOnlyList<string>> GetTemplateRows(string locale) => new[]
    {
        (IReadOnlyList<string>)new[] { Header(locale, "code"), Header(locale, "name"), Header(locale, "contactName"), Header(locale, "email"), Header(locale, "phone"), Header(locale, "city"), Header(locale, "address"), Header(locale, "isActive") },
        new[] { "CUST-001", locale == "bn-BD" ? "নমুনা গ্রাহক" : "Sample Customer", locale == "bn-BD" ? "যোগাযোগের নাম" : "Contact Name", "customer@example.test", "+8801712345678", locale == "bn-BD" ? "ঢাকা" : "Dhaka", locale == "bn-BD" ? "বাড়ি ১, রোড ১" : "House 1, Road 1", "true" }
    };
}

public sealed class CrmProductImportHandler : CrmImportHandlerBase
{
    public CrmProductImportHandler(ICrmCustomerRepository customers, ICrmProductRepository products, ICrmPriceListRepository priceLists,
        ICrmSalespersonRepository salespeople, IUserRepository users, ITenantMembershipRepository memberships)
        : base(customers, products, priceLists, salespeople, users, memberships) { }
    public override string ImportType => "crm-products";

    public override Task<List<ImportRowError>> ValidateRowAsync(Guid tenantId, Dictionary<string, string> row, int rowNumber, CancellationToken ct = default)
    {
        var errors = new List<ImportRowError>();
        if (string.IsNullOrWhiteSpace(Get(row, "code"))) errors.Add(new ImportRowError(rowNumber, "code", "code", "VALIDATION_REQUIRED", "VALIDATION_REQUIRED"));
        if (string.IsNullOrWhiteSpace(Get(row, "name"))) errors.Add(new ImportRowError(rowNumber, "name", "name", "VALIDATION_REQUIRED", "VALIDATION_REQUIRED"));
        if (!TryBool(Get(row, "isActive"), true, out _)) errors.Add(new ImportRowError(rowNumber, "isActive", "isActive", "VALIDATION_FAILED", "VALIDATION_FAILED"));
        return Task.FromResult(errors);
    }

    public override async Task CommitRowAsync(Guid tenantId, Dictionary<string, string> row, Guid? actorUserId, CancellationToken ct = default)
    {
        var code = Get(row, "code"); var name = Get(row, "name");
        if (await Products.GetByCodeAsync(tenantId, code, ct) is not null) return;
        var now = DateTime.UtcNow;
        await Products.AddAsync(new CrmProduct
        {
            TenantId = tenantId,
            Code = code,
            Name = name,
            IsActive = TryBool(Get(row, "isActive"), true, out var active) ? active : true,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        }, ct);
    }

    public override IReadOnlyList<IReadOnlyList<string>> GetTemplateRows(string locale) => new[]
    {
        (IReadOnlyList<string>)new[] { Header(locale, "code"), Header(locale, "name"), Header(locale, "isActive") },
        new[] { "PROD-001", locale == "bn-BD" ? "নমুনা পণ্য" : "Sample Product", "true" }
    };
}

public sealed class CrmPriceListItemImportHandler : CrmImportHandlerBase
{
    public CrmPriceListItemImportHandler(ICrmCustomerRepository customers, ICrmProductRepository products, ICrmPriceListRepository priceLists,
        ICrmSalespersonRepository salespeople, IUserRepository users, ITenantMembershipRepository memberships)
        : base(customers, products, priceLists, salespeople, users, memberships) { }
    public override string ImportType => "crm-price-list-items";

    public override async Task<List<ImportRowError>> ValidateRowAsync(Guid tenantId, Dictionary<string, string> row, int rowNumber, CancellationToken ct = default)
    {
        var errors = new List<ImportRowError>();
        var priceListCode = Get(row, "priceListCode");
        var productCode = Get(row, "productCode");
        if (string.IsNullOrWhiteSpace(priceListCode)) errors.Add(new ImportRowError(rowNumber, "priceListCode", "priceListCode", "VALIDATION_REQUIRED", "VALIDATION_REQUIRED"));
        else if (await PriceLists.GetByCodeAsync(tenantId, priceListCode, ct) is null)
            errors.Add(new ImportRowError(rowNumber, "priceListCode", "priceListCode", "PRICE_LIST_ITEM_UNAVAILABLE", "PRICE_LIST_ITEM_UNAVAILABLE"));
        if (string.IsNullOrWhiteSpace(productCode)) errors.Add(new ImportRowError(rowNumber, "productCode", "productCode", "VALIDATION_REQUIRED", "VALIDATION_REQUIRED"));
        else if (await Products.GetByCodeAsync(tenantId, productCode, ct) is null)
            errors.Add(new ImportRowError(rowNumber, "productCode", "productCode", "PRICE_LIST_ITEM_UNAVAILABLE", "PRICE_LIST_ITEM_UNAVAILABLE"));
        if (!int.TryParse(Get(row, "version"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var version) || version < 1)
            errors.Add(new ImportRowError(rowNumber, "version", "version", "VALIDATION_FAILED", "VALIDATION_FAILED"));
        if (!decimal.TryParse(Get(row, "unitPrice"), NumberStyles.Number, CultureInfo.InvariantCulture, out var price) || price < 0)
            errors.Add(new ImportRowError(rowNumber, "unitPrice", "unitPrice", "VALIDATION_FAILED", "VALIDATION_FAILED"));
        if (!TryBool(Get(row, "isActive"), true, out _)) errors.Add(new ImportRowError(rowNumber, "isActive", "isActive", "VALIDATION_FAILED", "VALIDATION_FAILED"));
        return errors;
    }

    public override async Task CommitRowAsync(Guid tenantId, Dictionary<string, string> row, Guid? actorUserId, CancellationToken ct = default)
    {
        var list = await PriceLists.GetByCodeAsync(tenantId, Get(row, "priceListCode"), ct);
        var product = await Products.GetByCodeAsync(tenantId, Get(row, "productCode"), ct);
        if (list is null || product is null) return;
        _ = int.TryParse(Get(row, "version"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var version);
        _ = decimal.TryParse(Get(row, "unitPrice"), NumberStyles.Number, CultureInfo.InvariantCulture, out var price);
        if (version < 1 || price < 0) return;
        if (await PriceLists.GetItemByVersionAsync(tenantId, list.Id, version, product.Id, ct) is not null) return;
        await PriceLists.AddItemAsync(new CrmPriceListItem
        {
            TenantId = tenantId,
            PriceListId = list.Id,
            Version = version,
            ProductId = product.Id,
            UnitPrice = decimal.Round(price, 2, MidpointRounding.AwayFromZero),
            IsActive = TryBool(Get(row, "isActive"), true, out var active) ? active : true,
            CreatedAtUtc = DateTime.UtcNow
        }, ct);
    }

    public override IReadOnlyList<IReadOnlyList<string>> GetTemplateRows(string locale) => new[]
    {
        (IReadOnlyList<string>)new[] { Header(locale, "priceListCode"), Header(locale, "version"), Header(locale, "productCode"), Header(locale, "unitPrice"), Header(locale, "isActive") },
        new[] { "ACME-2026", "1", "SOFA-3S", "60000", "true" }
    };
}

public sealed class CrmSalespersonImportHandler : CrmImportHandlerBase
{
    public CrmSalespersonImportHandler(ICrmCustomerRepository customers, ICrmProductRepository products, ICrmPriceListRepository priceLists,
        ICrmSalespersonRepository salespeople, IUserRepository users, ITenantMembershipRepository memberships)
        : base(customers, products, priceLists, salespeople, users, memberships) { }
    public override string ImportType => "crm-salespeople";

    public override async Task<List<ImportRowError>> ValidateRowAsync(Guid tenantId, Dictionary<string, string> row, int rowNumber, CancellationToken ct = default)
    {
        var errors = new List<ImportRowError>();
        if (string.IsNullOrWhiteSpace(Get(row, "code"))) errors.Add(new ImportRowError(rowNumber, "code", "code", "VALIDATION_REQUIRED", "VALIDATION_REQUIRED"));
        if (string.IsNullOrWhiteSpace(Get(row, "displayName"))) errors.Add(new ImportRowError(rowNumber, "displayName", "displayName", "VALIDATION_REQUIRED", "VALIDATION_REQUIRED"));
        var userId = Get(row, "userId");
        if (!string.IsNullOrWhiteSpace(userId))
        {
            if (!Guid.TryParse(userId, out var parsedUser) || await Users.GetByIdAsync(parsedUser, ct) is null)
                errors.Add(new ImportRowError(rowNumber, "userId", "userId", "VALIDATION_FAILED", "VALIDATION_FAILED"));
        }
        var membershipId = Get(row, "membershipId");
        if (!string.IsNullOrWhiteSpace(membershipId))
        {
            var membership = Guid.TryParse(membershipId, out var parsedMembership) ? await Memberships.GetByIdAsync(parsedMembership, ct) : null;
            if (membership is null || membership.TenantId != tenantId)
                errors.Add(new ImportRowError(rowNumber, "membershipId", "membershipId", "VALIDATION_FAILED", "VALIDATION_FAILED"));
        }
        if (!TryBool(Get(row, "isActive"), true, out _)) errors.Add(new ImportRowError(rowNumber, "isActive", "isActive", "VALIDATION_FAILED", "VALIDATION_FAILED"));
        return errors;
    }

    public override async Task CommitRowAsync(Guid tenantId, Dictionary<string, string> row, Guid? actorUserId, CancellationToken ct = default)
    {
        var code = Get(row, "code"); var displayName = Get(row, "displayName");
        if (await Salespeople.GetByCodeAsync(tenantId, code, ct) is not null) return;
        Guid? userId = Guid.TryParse(Get(row, "userId"), out var u) ? u : null;
        Guid? membershipId = Guid.TryParse(Get(row, "membershipId"), out var m) ? m : null;
        if (membershipId.HasValue)
        {
            var membership = await Memberships.GetByIdAsync(membershipId.Value, ct);
            if (membership is null || membership.TenantId != tenantId) return;
            userId ??= membership.UserId;
        }
        if (userId.HasValue && await Users.GetByIdAsync(userId.Value, ct) is null) return;
        if (userId.HasValue && await Salespeople.GetByUserIdAsync(tenantId, userId.Value, ct) is not null) return;
        var now = DateTime.UtcNow;
        await Salespeople.AddAsync(new CrmSalesperson
        {
            TenantId = tenantId,
            Code = code,
            DisplayName = displayName,
            EmployeeReference = string.IsNullOrWhiteSpace(Get(row, "employeeReference")) ? null : Get(row, "employeeReference"),
            UserId = userId,
            MembershipId = membershipId,
            IsActive = TryBool(Get(row, "isActive"), true, out var active) ? active : true,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        }, ct);
    }

    public override IReadOnlyList<IReadOnlyList<string>> GetTemplateRows(string locale) => new[]
    {
        (IReadOnlyList<string>)new[] { Header(locale, "code"), Header(locale, "displayName"), Header(locale, "employeeReference"), Header(locale, "userId"), Header(locale, "membershipId"), Header(locale, "isActive") },
        new[] { "SP-001", locale == "bn-BD" ? "নমুনা বিক্রয়কর্মী" : "Sample Salesperson", "EMP-001", "", "", "true" }
    };
}
