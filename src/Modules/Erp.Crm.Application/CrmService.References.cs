using System.Globalization;
using System.Text.RegularExpressions;
using Erp.Application;
using Erp.Domain.Entities;

namespace Erp.Modules.Crm.Application;

public sealed partial class CrmService
{
    private static string SafeKey(string prefix, string? variant)
        => prefix + ":" + Sha256((variant ?? string.Empty).Trim().ToLowerInvariant())[..20];

    private static string Required(string? value, string field, int maxLength)
    {
        var trimmed = (value ?? string.Empty).Trim();
        if (trimmed.Length == 0) throw new ErpException(422, ErrorCodes.ValidationFailed, $"{field} is required.", new { field });
        if (trimmed.Length > maxLength) throw new ErpException(422, ErrorCodes.ValidationFailed, $"{field} exceeds {maxLength} characters.", new { field });
        return trimmed;
    }

    private static string? Optional(string? value, int maxLength, string field)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        if (trimmed.Length > maxLength) throw new ErpException(422, ErrorCodes.ValidationFailed, $"{field} exceeds {maxLength} characters.", new { field });
        return trimmed;
    }

    private static CrmCustomerDto ToDto(CrmCustomer x) => new(x.Id, x.TenantId, x.Code, x.Name, x.ContactName, x.Email, x.Phone, x.City, x.Address, x.IsActive, x.CreatedAtUtc, x.UpdatedAtUtc);
    private static CrmProductDto ToDto(CrmProduct x) => new(x.Id, x.TenantId, x.Code, x.Name, x.IsActive, x.CreatedAtUtc, x.UpdatedAtUtc);
    private static CrmPriceListDto ToDto(CrmPriceList x) => new(x.Id, x.TenantId, x.Code, x.Name, x.Currency, x.IsActive, x.CreatedAtUtc, x.UpdatedAtUtc);
    private static CrmPriceListItemDto ToDto(CrmPriceListItem x, CrmPriceList? list, CrmProduct? product) => new(x.Id, x.TenantId, x.PriceListId, list?.Code, list?.Name, x.Version, x.ProductId, product?.Code, product?.Name, x.UnitPrice, x.IsActive, x.EffectiveFromUtc, x.EffectiveToUtc, x.CreatedAtUtc);
    private static CrmSalespersonDto ToDto(CrmSalesperson x) => new(x.Id, x.TenantId, x.Code, x.DisplayName, x.EmployeeReference, x.UserId, x.MembershipId, x.IsActive, x.CreatedAtUtc, x.UpdatedAtUtc);

    public async Task<IReadOnlyList<CrmCustomerDto>> ListCustomersAsync(Guid tenantId, string? search = null, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.CustomersRead, ct: ct);
        var term = search?.Trim() ?? string.Empty;
        return await MetadataAsync(tenantId, SafeKey("customers", term), async () => (await _customers.ListAsync(tenantId, term, true, ct)).Select(ToDto).ToList(), ct);
    }

    public async Task<CrmCustomerDto> CreateCustomerAsync(Guid tenantId, CrmCustomerRequest request, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.CustomersManage, ct: ct);
        var code = Required(request.Code, nameof(request.Code), 64);
        var name = Required(request.Name, nameof(request.Name), 256);
        if (await _customers.GetByCodeAsync(tenantId, code, ct) is not null) throw new ErpException(409, ErrorCodes.Conflict, "Customer code already exists.", new { field = "code" });
        var email = Optional(request.Email, 256, "email");
        if (email is not null && !Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$")) throw new ErpException(422, ErrorCodes.ValidationFailed, "Email is invalid.", new { field = "email" });
        var now = _clock.UtcNow;
        var entity = new CrmCustomer
        {
            TenantId = tenantId,
            Code = code,
            Name = name,
            ContactName = Optional(request.ContactName, 160, "contactName"),
            Email = email,
            Phone = Optional(request.Phone, 32, "phone"),
            City = Optional(request.City, 128, "city"),
            Address = Optional(request.Address, 512, "address"),
            IsActive = request.IsActive ?? true,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        await _customers.AddAsync(entity, ct);
        await _uow.SaveChangesAsync(ct);
        await AppendAuditAsync(tenantId, "crm.customer.create", "CrmCustomer", entity.Id, new { entity.Code, entity.Name, entity.IsActive }, ct: ct);
        await InvalidateMetadataAsync(tenantId, ct);
        return ToDto(entity);
    }

    public async Task<CrmCustomerDto> UpdateCustomerAsync(Guid tenantId, Guid id, CrmCustomerRequest request, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.CustomersManage, ct: ct);
        var entity = await _customers.GetByIdAsync(tenantId, id, ct) ?? throw NotFound();
        var code = Required(request.Code ?? entity.Code, nameof(request.Code), 64);
        var name = Required(request.Name ?? entity.Name, nameof(request.Name), 256);
        if (!string.Equals(code, entity.Code, StringComparison.Ordinal) && await _customers.GetByCodeAsync(tenantId, code, ct) is not null)
            throw new ErpException(409, ErrorCodes.Conflict, "Customer code already exists.", new { field = "code" });
        var before = ToDto(entity);
        entity.Code = code; entity.Name = name;
        entity.ContactName = request.ContactName is null ? entity.ContactName : Optional(request.ContactName, 160, "contactName");
        entity.Email = request.Email is null ? entity.Email : Optional(request.Email, 256, "email");
        if (entity.Email is not null && !Regex.IsMatch(entity.Email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$")) throw new ErpException(422, ErrorCodes.ValidationFailed, "Email is invalid.", new { field = "email" });
        entity.Phone = request.Phone is null ? entity.Phone : Optional(request.Phone, 32, "phone");
        entity.City = request.City is null ? entity.City : Optional(request.City, 128, "city");
        entity.Address = request.Address is null ? entity.Address : Optional(request.Address, 512, "address");
        if (request.IsActive.HasValue) entity.IsActive = request.IsActive.Value;
        entity.UpdatedAtUtc = _clock.UtcNow;
        await _customers.UpdateAsync(entity, ct);
        await _uow.SaveChangesAsync(ct);
        await AppendAuditAsync(tenantId, "crm.customer.update", "CrmCustomer", entity.Id, new { before, after = ToDto(entity) }, ct: ct);
        await InvalidateMetadataAsync(tenantId, ct);
        return ToDto(entity);
    }

    public async Task DeleteCustomerAsync(Guid tenantId, Guid id, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.CustomersManage, ct: ct);
        var entity = await _customers.GetByIdAsync(tenantId, id, ct) ?? throw NotFound();
        if (await _customers.IsReferencedByDealAsync(tenantId, id, ct)) throw new ErpException(409, ErrorCodes.Conflict, "Customer is referenced by deals.");
        await _customers.DeleteAsync(entity, ct);
        await _uow.SaveChangesAsync(ct);
        await AppendAuditAsync(tenantId, "crm.customer.delete", "CrmCustomer", entity.Id, new { entity.Code, entity.Name }, ct: ct);
        await InvalidateMetadataAsync(tenantId, ct);
    }

    public async Task<IReadOnlyList<CrmProductDto>> ListProductsAsync(Guid tenantId, string? search = null, Guid? priceListId = null, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.ProductsRead, ct: ct);
        var variant = (search?.Trim() ?? string.Empty) + "|" + (priceListId?.ToString("D") ?? string.Empty);
        return await MetadataAsync(tenantId, SafeKey("products", variant), async () => (await _products.ListAsync(tenantId, search, priceListId, true, ct)).Select(ToDto).ToList(), ct);
    }

    public async Task<CrmProductDto> CreateProductAsync(Guid tenantId, CrmProductRequest request, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.ProductsManage, ct: ct);
        var code = Required(request.Code, "code", 64);
        var name = Required(request.Name, "name", 256);
        if (await _products.GetByCodeAsync(tenantId, code, ct) is not null) throw new ErpException(409, ErrorCodes.Conflict, "Product code already exists.", new { field = "code" });
        var now = _clock.UtcNow;
        var entity = new CrmProduct { TenantId = tenantId, Code = code, Name = name, IsActive = request.IsActive ?? true, CreatedAtUtc = now, UpdatedAtUtc = now };
        await _products.AddAsync(entity, ct);
        await _uow.SaveChangesAsync(ct);
        await AppendAuditAsync(tenantId, "crm.product.create", "CrmProduct", entity.Id, new { entity.Code, entity.Name }, ct: ct);
        await InvalidateMetadataAsync(tenantId, ct);
        return ToDto(entity);
    }

    public async Task<CrmProductDto> UpdateProductAsync(Guid tenantId, Guid id, CrmProductRequest request, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.ProductsManage, ct: ct);
        var entity = await _products.GetByIdAsync(tenantId, id, ct) ?? throw NotFound();
        var code = Required(request.Code ?? entity.Code, "code", 64);
        var name = Required(request.Name ?? entity.Name, "name", 256);
        if (!string.Equals(code, entity.Code, StringComparison.Ordinal) && await _products.GetByCodeAsync(tenantId, code, ct) is not null)
            throw new ErpException(409, ErrorCodes.Conflict, "Product code already exists.", new { field = "code" });
        var before = ToDto(entity);
        entity.Code = code; entity.Name = name; if (request.IsActive.HasValue) entity.IsActive = request.IsActive.Value; entity.UpdatedAtUtc = _clock.UtcNow;
        await _products.UpdateAsync(entity, ct);
        await _uow.SaveChangesAsync(ct);
        await AppendAuditAsync(tenantId, "crm.product.update", "CrmProduct", entity.Id, new { before, after = ToDto(entity) }, ct: ct);
        await InvalidateMetadataAsync(tenantId, ct);
        return ToDto(entity);
    }

    public async Task DeleteProductAsync(Guid tenantId, Guid id, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.ProductsManage, ct: ct);
        var entity = await _products.GetByIdAsync(tenantId, id, ct) ?? throw NotFound();
        if (await _products.IsReferencedByQuotationAsync(tenantId, id, ct)) throw new ErpException(409, ErrorCodes.Conflict, "Product is referenced by quotations.");
        await _products.DeleteAsync(entity, ct);
        await _uow.SaveChangesAsync(ct);
        await AppendAuditAsync(tenantId, "crm.product.delete", "CrmProduct", entity.Id, new { entity.Code }, ct: ct);
        await InvalidateMetadataAsync(tenantId, ct);
    }

    public async Task<IReadOnlyList<CrmPriceListDto>> ListPriceListsAsync(Guid tenantId, string? search = null, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.PriceListsRead, ct: ct);
        var term = search?.Trim() ?? string.Empty;
        return await MetadataAsync(tenantId, SafeKey("pricelists", term), async () => (await _priceLists.ListAsync(tenantId, term, true, ct)).Select(ToDto).ToList(), ct);
    }

    public async Task<CrmPriceListDto> CreatePriceListAsync(Guid tenantId, CrmPriceListRequest request, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.PriceListsManage, ct: ct);
        var code = Required(request.Code, "code", 64);
        var name = Required(request.Name, "name", 256);
        var currency = string.IsNullOrWhiteSpace(request.Currency) ? "BDT" : request.Currency.Trim().ToUpperInvariant();
        if (currency != "BDT") throw new ErpException(422, ErrorCodes.ValidationFailed, "Only BDT currency is supported.", new { field = "currency" });
        if (await _priceLists.GetByCodeAsync(tenantId, code, ct) is not null) throw new ErpException(409, ErrorCodes.Conflict, "Price list code already exists.", new { field = "code" });
        var now = _clock.UtcNow;
        var entity = new CrmPriceList { TenantId = tenantId, Code = code, Name = name, Currency = currency, IsActive = request.IsActive ?? true, CreatedAtUtc = now, UpdatedAtUtc = now };
        await _priceLists.AddAsync(entity, ct);
        await _uow.SaveChangesAsync(ct);
        await AppendAuditAsync(tenantId, "crm.pricelist.create", "CrmPriceList", entity.Id, new { entity.Code, entity.Name }, ct: ct);
        await InvalidateMetadataAsync(tenantId, ct);
        return ToDto(entity);
    }

    public async Task<CrmPriceListDto> UpdatePriceListAsync(Guid tenantId, Guid id, CrmPriceListRequest request, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.PriceListsManage, ct: ct);
        var entity = await _priceLists.GetByIdAsync(tenantId, id, ct) ?? throw NotFound();
        var code = Required(request.Code ?? entity.Code, "code", 64);
        var name = Required(request.Name ?? entity.Name, "name", 256);
        var currency = string.IsNullOrWhiteSpace(request.Currency) ? entity.Currency : request.Currency.Trim().ToUpperInvariant();
        if (currency != "BDT") throw new ErpException(422, ErrorCodes.ValidationFailed, "Only BDT currency is supported.", new { field = "currency" });
        if (!string.Equals(code, entity.Code, StringComparison.Ordinal) && await _priceLists.GetByCodeAsync(tenantId, code, ct) is not null)
            throw new ErpException(409, ErrorCodes.Conflict, "Price list code already exists.", new { field = "code" });
        var before = ToDto(entity);
        entity.Code = code; entity.Name = name; entity.Currency = currency; if (request.IsActive.HasValue) entity.IsActive = request.IsActive.Value; entity.UpdatedAtUtc = _clock.UtcNow;
        await _priceLists.UpdateAsync(entity, ct);
        await _uow.SaveChangesAsync(ct);
        await AppendAuditAsync(tenantId, "crm.pricelist.update", "CrmPriceList", entity.Id, new { before, after = ToDto(entity) }, ct: ct);
        await InvalidateMetadataAsync(tenantId, ct);
        return ToDto(entity);
    }

    public async Task DeletePriceListAsync(Guid tenantId, Guid id, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.PriceListsManage, ct: ct);
        var entity = await _priceLists.GetByIdAsync(tenantId, id, ct) ?? throw NotFound();
        var items = await _priceLists.ListItemsAsync(tenantId, id, null, true, ct);
        foreach (var item in items) await _priceLists.DeleteItemAsync(item, ct);
        await _priceLists.DeleteAsync(entity, ct);
        await _uow.SaveChangesAsync(ct);
        await AppendAuditAsync(tenantId, "crm.pricelist.delete", "CrmPriceList", entity.Id, new { entity.Code }, ct: ct);
        await InvalidateMetadataAsync(tenantId, ct);
    }

    public async Task<IReadOnlyList<CrmPriceListItemDto>> ListPriceListItemsAsync(Guid tenantId, Guid? priceListId = null, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.PriceListsRead, ct: ct);
        var items = await _priceLists.ListItemsAsync(tenantId, priceListId, null, true, ct);
        var lists = await _priceLists.ListAsync(tenantId, null, true, ct);
        var products = await _products.ListAsync(tenantId, null, null, true, ct);
        var listMap = lists.ToDictionary(x => x.Id);
        var productMap = products.ToDictionary(x => x.Id);
        return items.Select(i => ToDto(i, listMap.GetValueOrDefault(i.PriceListId), productMap.GetValueOrDefault(i.ProductId))).ToList();
    }

    private async Task ValidatePriceListItemAsync(Guid tenantId, CrmPriceListItemRequest request, CancellationToken ct)
    {
        if (request.PriceListId == Guid.Empty) throw new ErpException(422, ErrorCodes.ValidationFailed, "priceListId is required.", new { field = "priceListId" });
        if (request.ProductId == Guid.Empty) throw new ErpException(422, ErrorCodes.ValidationFailed, "productId is required.", new { field = "productId" });
        if (await _priceLists.GetByIdAsync(tenantId, request.PriceListId, ct) is null) throw new ErpException(422, ErrorCodes.ValidationFailed, "Price list not found.", new { field = "priceListId" });
        if (await _products.GetByIdAsync(tenantId, request.ProductId, ct) is null) throw new ErpException(422, ErrorCodes.ValidationFailed, "Product not found.", new { field = "productId" });
        if (request.Version.HasValue && request.Version.Value < 1) throw new ErpException(422, ErrorCodes.ValidationFailed, "Version must be at least 1.", new { field = "version" });
        if (!request.UnitPrice.HasValue || request.UnitPrice.Value < 0) throw new ErpException(422, ErrorCodes.ValidationFailed, "Unit price must be non-negative.", new { field = "unitPrice" });
        if (request.EffectiveFromUtc.HasValue && request.EffectiveToUtc.HasValue && request.EffectiveToUtc < request.EffectiveFromUtc)
            throw new ErpException(422, ErrorCodes.ValidationFailed, "EffectiveTo must not precede EffectiveFrom.", new { field = "effectiveToUtc" });
    }

    public async Task<CrmPriceListItemDto> CreatePriceListItemAsync(Guid tenantId, CrmPriceListItemRequest request, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.PriceListsManage, ct: ct);
        await ValidatePriceListItemAsync(tenantId, request, ct);
        var existingItems = await _priceLists.ListItemsAsync(tenantId, request.PriceListId, request.ProductId, true, ct);
        var version = request.Version ?? ((existingItems.Count == 0 ? 0 : existingItems.Max(i => i.Version)) + 1);
        if (await _priceLists.GetItemByVersionAsync(tenantId, request.PriceListId, version, request.ProductId, ct) is not null)
            throw new ErpException(409, ErrorCodes.Conflict, "Price list item already exists for this version and product.", new { field = "version" });
        var entity = new CrmPriceListItem
        {
            TenantId = tenantId,
            PriceListId = request.PriceListId,
            Version = version,
            ProductId = request.ProductId,
            UnitPrice = decimal.Round(request.UnitPrice!.Value, 2, MidpointRounding.AwayFromZero),
            IsActive = request.IsActive ?? true,
            EffectiveFromUtc = request.EffectiveFromUtc,
            EffectiveToUtc = request.EffectiveToUtc,
            CreatedAtUtc = _clock.UtcNow
        };
        await _priceLists.AddItemAsync(entity, ct);
        await _uow.SaveChangesAsync(ct);
        await AppendAuditAsync(tenantId, "crm.pricelistitem.create", "CrmPriceListItem", entity.Id, new { entity.PriceListId, entity.ProductId, entity.Version, entity.UnitPrice }, ct: ct);
        await InvalidateMetadataAsync(tenantId, ct);
        return ToDto(entity, await _priceLists.GetByIdAsync(tenantId, entity.PriceListId, ct), await _products.GetByIdAsync(tenantId, entity.ProductId, ct));
    }

    public async Task<CrmPriceListItemDto> UpdatePriceListItemAsync(Guid tenantId, Guid id, CrmPriceListItemRequest request, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.PriceListsManage, ct: ct);
        var entity = await _priceLists.GetItemAsync(tenantId, id, ct) ?? throw NotFound();
        var merged = request with
        {
            PriceListId = request.PriceListId == Guid.Empty ? entity.PriceListId : request.PriceListId,
            ProductId = request.ProductId == Guid.Empty ? entity.ProductId : request.ProductId,
            Version = request.Version ?? entity.Version,
            UnitPrice = request.UnitPrice ?? entity.UnitPrice
        };
        await ValidatePriceListItemAsync(tenantId, merged, ct);
        if (merged.PriceListId != entity.PriceListId || merged.Version != entity.Version || merged.ProductId != entity.ProductId)
        {
            if (await _priceLists.GetItemByVersionAsync(tenantId, merged.PriceListId, merged.Version!.Value, merged.ProductId, ct) is { } conflict && conflict.Id != entity.Id)
                throw new ErpException(409, ErrorCodes.Conflict, "Price list item already exists for this version and product.", new { field = "version" });
        }
        var before = ToDto(entity, await _priceLists.GetByIdAsync(tenantId, entity.PriceListId, ct), await _products.GetByIdAsync(tenantId, entity.ProductId, ct));
        entity.PriceListId = merged.PriceListId; entity.Version = merged.Version!.Value; entity.ProductId = merged.ProductId;
        entity.UnitPrice = decimal.Round(merged.UnitPrice!.Value, 2, MidpointRounding.AwayFromZero);
        if (request.IsActive.HasValue) entity.IsActive = request.IsActive.Value;
        if (request.EffectiveFromUtc.HasValue) entity.EffectiveFromUtc = request.EffectiveFromUtc;
        if (request.EffectiveToUtc.HasValue) entity.EffectiveToUtc = request.EffectiveToUtc;
        await _priceLists.UpdateItemAsync(entity, ct);
        await _uow.SaveChangesAsync(ct);
        await AppendAuditAsync(tenantId, "crm.pricelistitem.update", "CrmPriceListItem", entity.Id, new { before, after = new { entity.UnitPrice, entity.Version, entity.IsActive } }, ct: ct);
        await InvalidateMetadataAsync(tenantId, ct);
        return ToDto(entity, await _priceLists.GetByIdAsync(tenantId, entity.PriceListId, ct), await _products.GetByIdAsync(tenantId, entity.ProductId, ct));
    }

    public async Task DeletePriceListItemAsync(Guid tenantId, Guid id, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.PriceListsManage, ct: ct);
        var entity = await _priceLists.GetItemAsync(tenantId, id, ct) ?? throw NotFound();
        await _priceLists.DeleteItemAsync(entity, ct);
        await _uow.SaveChangesAsync(ct);
        await AppendAuditAsync(tenantId, "crm.pricelistitem.delete", "CrmPriceListItem", entity.Id, new { entity.PriceListId, entity.ProductId, entity.Version }, ct: ct);
        await InvalidateMetadataAsync(tenantId, ct);
    }

    public async Task<IReadOnlyList<CrmSalespersonDto>> ListSalespeopleAsync(Guid tenantId, string? search = null, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.SalespeopleRead, ct: ct);
        var term = search?.Trim() ?? string.Empty;
        return await MetadataAsync(tenantId, SafeKey("salespeople", term), async () => (await _salespeople.ListAsync(tenantId, term, true, ct)).Select(ToDto).ToList(), ct);
    }

    private async Task ValidateSalespersonLinksAsync(Guid tenantId, Guid? userId, Guid? membershipId, CancellationToken ct)
    {
        if (membershipId.HasValue)
        {
            var membership = await _memberships.GetByIdAsync(membershipId.Value, ct);
            if (membership is null || membership.TenantId != tenantId) throw new ErpException(422, ErrorCodes.ValidationFailed, "Membership not found for tenant.", new { field = "membershipId" });
        }
        if (userId.HasValue && await _users.GetByIdAsync(userId.Value, ct) is null)
            throw new ErpException(422, ErrorCodes.ValidationFailed, "User not found.", new { field = "userId" });
    }

    public async Task<CrmSalespersonDto> CreateSalespersonAsync(Guid tenantId, CrmSalespersonRequest request, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.SalespeopleManage, ct: ct);
        var code = Required(request.Code, "code", 64);
        var name = Required(request.DisplayName, "displayName", 256);
        if (await _salespeople.GetByCodeAsync(tenantId, code, ct) is not null) throw new ErpException(409, ErrorCodes.Conflict, "Salesperson code already exists.", new { field = "code" });
        var membershipId = request.MembershipId;
        var userId = request.UserId;
        if (membershipId.HasValue)
        {
            var membership = await _memberships.GetByIdAsync(membershipId.Value, ct);
            if (membership is null || membership.TenantId != tenantId) throw new ErpException(422, ErrorCodes.ValidationFailed, "Membership not found for tenant.", new { field = "membershipId" });
            userId ??= membership.UserId;
        }
        else if (userId.HasValue)
        {
            var membership = await _memberships.GetByTenantAndUserAsync(tenantId, userId.Value, ct);
            membershipId = membership?.Id;
        }
        await ValidateSalespersonLinksAsync(tenantId, userId, membershipId, ct);
        if (userId.HasValue && await _salespeople.GetByUserIdAsync(tenantId, userId.Value, ct) is not null)
            throw new ErpException(409, ErrorCodes.Conflict, "Salesperson already mapped to this user.", new { field = "userId" });
        var now = _clock.UtcNow;
        var entity = new CrmSalesperson
        {
            TenantId = tenantId,
            Code = code,
            DisplayName = name,
            EmployeeReference = Optional(request.EmployeeReference, 64, "employeeReference"),
            UserId = userId,
            MembershipId = membershipId,
            IsActive = request.IsActive ?? true,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        await _salespeople.AddAsync(entity, ct);
        await _uow.SaveChangesAsync(ct);
        await AppendAuditAsync(tenantId, "crm.salesperson.create", "CrmSalesperson", entity.Id, new { entity.Code, entity.DisplayName, entity.UserId, entity.IsActive }, ct: ct);
        await InvalidateMetadataAsync(tenantId, ct);
        return ToDto(entity);
    }

    public async Task<CrmSalespersonDto> UpdateSalespersonAsync(Guid tenantId, Guid id, CrmSalespersonRequest request, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.SalespeopleManage, ct: ct);
        var entity = await _salespeople.GetByIdAsync(tenantId, id, ct) ?? throw NotFound();
        var code = Required(request.Code ?? entity.Code, "code", 64);
        var name = Required(request.DisplayName ?? entity.DisplayName, "displayName", 256);
        if (!string.Equals(code, entity.Code, StringComparison.Ordinal) && await _salespeople.GetByCodeAsync(tenantId, code, ct) is not null)
            throw new ErpException(409, ErrorCodes.Conflict, "Salesperson code already exists.", new { field = "code" });
        var userId = request.UserId ?? entity.UserId;
        var membershipId = request.MembershipId ?? entity.MembershipId;
        if (request.MembershipId.HasValue)
        {
            var membership = await _memberships.GetByIdAsync(request.MembershipId.Value, ct);
            if (membership is null || membership.TenantId != tenantId) throw new ErpException(422, ErrorCodes.ValidationFailed, "Membership not found for tenant.", new { field = "membershipId" });
            if (!request.UserId.HasValue) userId = membership.UserId;
        }
        await ValidateSalespersonLinksAsync(tenantId, userId, membershipId, ct);
        if (userId.HasValue && userId != entity.UserId && await _salespeople.GetByUserIdAsync(tenantId, userId.Value, ct) is not null)
            throw new ErpException(409, ErrorCodes.Conflict, "Salesperson already mapped to this user.", new { field = "userId" });
        var before = ToDto(entity);
        entity.Code = code; entity.DisplayName = name; entity.UserId = userId; entity.MembershipId = membershipId;
        entity.EmployeeReference = request.EmployeeReference is null ? entity.EmployeeReference : Optional(request.EmployeeReference, 64, "employeeReference");
        if (request.IsActive.HasValue) entity.IsActive = request.IsActive.Value;
        entity.UpdatedAtUtc = _clock.UtcNow;
        await _salespeople.UpdateAsync(entity, ct);
        await _uow.SaveChangesAsync(ct);
        await AppendAuditAsync(tenantId, "crm.salesperson.update", "CrmSalesperson", entity.Id, new { before, after = ToDto(entity) }, ct: ct);
        await InvalidateMetadataAsync(tenantId, ct);
        return ToDto(entity);
    }

    public async Task DeleteSalespersonAsync(Guid tenantId, Guid id, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.SalespeopleManage, ct: ct);
        var entity = await _salespeople.GetByIdAsync(tenantId, id, ct) ?? throw NotFound();
        if (await _salespeople.IsReferencedByDealAsync(tenantId, id, ct)) throw new ErpException(409, ErrorCodes.Conflict, "Salesperson is referenced by deals.");
        await _salespeople.DeleteAsync(entity, ct);
        await _uow.SaveChangesAsync(ct);
        await AppendAuditAsync(tenantId, "crm.salesperson.delete", "CrmSalesperson", entity.Id, new { entity.Code }, ct: ct);
        await InvalidateMetadataAsync(tenantId, ct);
    }

    private static CrmSettingsDto BuildSettingsDto(Dictionary<string, string> raw)
    {
        static decimal Dec(Dictionary<string, string> r, string k, decimal d) => r.TryGetValue(k, out var v) && decimal.TryParse(v, NumberStyles.Number, CultureInfo.InvariantCulture, out var x) ? x : d;
        static int Int(Dictionary<string, string> r, string k, int d) => r.TryGetValue(k, out var v) && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out var x) ? x : d;
        static string Str(Dictionary<string, string> r, string k, string d) => r.TryGetValue(k, out var v) ? v : d;
        static bool Bool(Dictionary<string, string> r, string k, bool d) => r.TryGetValue(k, out var v) && bool.TryParse(v, out var x) ? x : d;
        return new CrmSettingsDto(
            Dec(raw, "Crm:Quotation:ApprovalThreshold", 100000m),
            Int(raw, "Crm:Quotation:ValidityDays", 15),
            Str(raw, "Crm:Quotation:DefaultCurrency", "BDT"),
            Str(raw, "Crm:Quotation:DealStages", "Open,Won,Lost"),
            Str(raw, "Crm:Quotation:CancelReasons", "AcceptedOtherVersion,DiscardedDraft,DealLost"),
            Int(raw, "Crm:Quotation:ExpiringSoonDays", 3),
            Int(raw, "Crm:Idempotency:LifetimeDays", 30),
            Str(raw, "Crm:Quotation:TimeZone", "Asia/Dhaka"),
            Str(raw, "Crm:Quotation:PdfTermsText", string.Empty),
            Bool(raw, "Crm:Approval:AllowSelfApprovalForSoleDirector", false),
            new Dictionary<string, string>(raw, StringComparer.Ordinal));
    }

    public async Task<CrmSettingsDto> GetSettingsAsync(Guid tenantId, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.SettingsManage, ct: ct);
        return BuildSettingsDto(await GetRawSettingsAsync(tenantId, ct));
    }

    public async Task<CrmSettingsDto> UpdateSettingsAsync(Guid tenantId, CrmSettingsUpdateRequest request, CancellationToken ct = default)
    {
        await RequireAsync(tenantId, CrmPermissions.SettingsManage, ct: ct);
        var beforeRaw = await GetRawSettingsAsync(tenantId, ct);
        var raw = new Dictionary<string, string>(beforeRaw, StringComparer.Ordinal);
        if (request.Settings is not null)
            foreach (var kv in request.Settings) raw[kv.Key] = kv.Value ?? string.Empty;
        void Set(string key, string value) => raw[key] = value;
        if (request.ApprovalThreshold.HasValue) Set("Crm:Quotation:ApprovalThreshold", request.ApprovalThreshold.Value.ToString(CultureInfo.InvariantCulture));
        if (request.ValidityDays.HasValue) Set("Crm:Quotation:ValidityDays", request.ValidityDays.Value.ToString(CultureInfo.InvariantCulture));
        if (request.DefaultCurrency is not null) Set("Crm:Quotation:DefaultCurrency", request.DefaultCurrency.Trim().ToUpperInvariant());
        if (request.DealStages is not null) Set("Crm:Quotation:DealStages", request.DealStages.Trim());
        if (request.CancelReasons is not null) Set("Crm:Quotation:CancelReasons", request.CancelReasons.Trim());
        if (request.ExpiringSoonDays.HasValue) Set("Crm:Quotation:ExpiringSoonDays", request.ExpiringSoonDays.Value.ToString(CultureInfo.InvariantCulture));
        if (request.IdempotencyLifetimeDays.HasValue) Set("Crm:Idempotency:LifetimeDays", request.IdempotencyLifetimeDays.Value.ToString(CultureInfo.InvariantCulture));
        if (request.TimeZone is not null) Set("Crm:Quotation:TimeZone", request.TimeZone.Trim());
        if (request.PdfTermsText is not null) Set("Crm:Quotation:PdfTermsText", request.PdfTermsText);
        if (request.AllowSelfApprovalForSoleDirector.HasValue) Set("Crm:Approval:AllowSelfApprovalForSoleDirector", request.AllowSelfApprovalForSoleDirector.Value ? "true" : "false");

        static bool TryDec(string? v, out decimal d) { d = 0; return decimal.TryParse(v, NumberStyles.Number, CultureInfo.InvariantCulture, out d); }
        static bool TryInt(string? v, out int i) { i = 0; return int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out i); }
        var errors = new List<string>();
        if (!raw.TryGetValue("Crm:Quotation:ApprovalThreshold", out var rawThreshold) || !TryDec(rawThreshold, out var threshold) || threshold < 0) errors.Add("Crm:Quotation:ApprovalThreshold");
        if (!raw.TryGetValue("Crm:Quotation:ValidityDays", out var rawValidity) || !TryInt(rawValidity, out var validity) || validity < 1 || validity > 365) errors.Add("Crm:Quotation:ValidityDays");
        if (!raw.TryGetValue("Crm:Quotation:DefaultCurrency", out var currency) || !string.Equals(currency, "BDT", StringComparison.OrdinalIgnoreCase)) errors.Add("Crm:Quotation:DefaultCurrency");
        if (!raw.TryGetValue("Crm:Quotation:DealStages", out var stages) || !string.Equals(stages, "Open,Won,Lost", StringComparison.Ordinal)) errors.Add("Crm:Quotation:DealStages");
        if (!raw.TryGetValue("Crm:Quotation:CancelReasons", out var reasons) || !string.Equals(reasons, "AcceptedOtherVersion,DiscardedDraft,DealLost", StringComparison.Ordinal)) errors.Add("Crm:Quotation:CancelReasons");
        if (!raw.TryGetValue("Crm:Quotation:ExpiringSoonDays", out var rawExpiring) || !TryInt(rawExpiring, out var expiring) || expiring < 1 || expiring > 365) errors.Add("Crm:Quotation:ExpiringSoonDays");
        if (!raw.TryGetValue("Crm:Idempotency:LifetimeDays", out var rawLifetime) || !TryInt(rawLifetime, out var lifetime) || lifetime < 1 || lifetime > 365) errors.Add("Crm:Idempotency:LifetimeDays");
        if (!raw.TryGetValue("Crm:Quotation:TimeZone", out var tz) || string.IsNullOrWhiteSpace(tz)) errors.Add("Crm:Quotation:TimeZone");
        else { try { TimeZoneInfo.FindSystemTimeZoneById(tz); } catch { errors.Add("Crm:Quotation:TimeZone"); } }
        if (!raw.TryGetValue("Crm:Quotation:PdfTermsText", out var terms) || (terms?.Length ?? 0) > 1000) errors.Add("Crm:Quotation:PdfTermsText");
        if (!raw.TryGetValue("Crm:Approval:AllowSelfApprovalForSoleDirector", out var selfApproval) || !bool.TryParse(selfApproval, out _)) errors.Add("Crm:Approval:AllowSelfApprovalForSoleDirector");
        if (errors.Count > 0) throw new ErpException(422, ErrorCodes.ValidationFailed, "Invalid CRM settings: " + string.Join(", ", errors), new { fields = errors });

        var now = _clock.UtcNow;
        var changed = new Dictionary<string, string>();
        foreach (var kv in raw.Where(k => CrmConstants.SettingDefaults.ContainsKey(k.Key)))
        {
            if (beforeRaw.TryGetValue(kv.Key, out var old) && string.Equals(old, kv.Value, StringComparison.Ordinal)) continue;
            var entity = await _settings.GetAsync(tenantId, kv.Key, ct);
            if (entity is null)
            {
                await _settings.AddAsync(new CrmSetting { TenantId = tenantId, Key = kv.Key, Value = kv.Value, UpdatedAtUtc = now, UpdatedByUserId = _context.UserId }, ct);
            }
            else
            {
                entity.Value = kv.Value; entity.UpdatedAtUtc = now; entity.UpdatedByUserId = _context.UserId;
                await _settings.UpdateAsync(entity, ct);
            }
            changed[kv.Key] = kv.Value;
        }
        await _uow.SaveChangesAsync(ct);
        await AppendAuditAsync(tenantId, "crm.settings.update", "CrmSetting", tenantId, new { before = beforeRaw, after = raw, changed }, ct: ct);
        await InvalidateMetadataAsync(tenantId, ct);
        return BuildSettingsDto(raw);
    }
}
