using Erp.Application;
using Erp.DbMigrator;
using Erp.Domain.Entities;
using Erp.Infrastructure;
using Erp.Infrastructure.Persistence;
using Erp.Modules.Crm.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Autofac;

var recreate = args.Any(a => string.Equals(a, "--recreate", StringComparison.OrdinalIgnoreCase));
var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
    .AddEnvironmentVariables()
    .AddCommandLine(args)
    .Build();

using var application = await AbpApplicationFactory.CreateAsync<ErpDbMigratorModule>(options =>
{
    options.Services.ReplaceConfiguration(configuration);
    options.Services.AddLogging(builder => builder.AddSimpleConsole(o => o.SingleLine = true));
    options.UseAutofac();
});

await application.InitializeAsync();
Console.WriteLine(recreate
    ? "Provisioning a clean ERP database (recreate + migrate + seed)..."
    : "Applying ERP migrations and idempotent demo seed...");
await application.ServiceProvider.InitializeErpDatabaseAsync(recreate);
Console.WriteLine("ERP database provisioning completed.");

var seedIndex = Array.FindIndex(args, a => string.Equals(a, "--crm-demo-seed", StringComparison.OrdinalIgnoreCase));
if (seedIndex >= 0)
{
    if (args.Length < seedIndex + 3)
        throw new InvalidOperationException("Usage: Erp.DbMigrator --crm-demo-seed <TENANT_CODE> <AcmeScenario|BulkVolume>");
    if (!configuration.GetValue("Crm:DemoData:Enabled", false))
        throw new InvalidOperationException("CRM demo data seeding is disabled. Set Crm__DemoData__Enabled=true in the test environment only.");
    var tenantCode = args[seedIndex + 1];
    var profile = args[seedIndex + 2];
    if (profile is not ("AcmeScenario" or "BulkVolume" or "Both"))
        throw new InvalidOperationException("CRM demo profile must be AcmeScenario, BulkVolume or Both.");
    using var scope = application.ServiceProvider.CreateScope();
    var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();
    tenantContext.IsGlobalAccess = true;
    var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
    var tenant = await db.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Code == tenantCode)
        ?? throw new InvalidOperationException($"Tenant '{tenantCode}' was not found.");
    tenantContext.IsGlobalAccess = false;
    tenantContext.TenantId = tenant.Id;
    tenantContext.UserId = null;
    var seeder = scope.ServiceProvider.GetRequiredService<CrmDemoDataSeeder>();
    CrmDemoSeedResult result;
    if (profile == "Both")
    {
        var acme = await seeder.SeedAsync(tenant.Id, "AcmeScenario", false);
        var bulk = await seeder.SeedAsync(tenant.Id, "BulkVolume", false);
        result = new CrmDemoSeedResult("Both", tenant.Id, acme.AlreadySeeded && bulk.AlreadySeeded,
            acme.Created.Concat(bulk.Created).GroupBy(k => k.Key).ToDictionary(g => g.Key, g => g.Sum(x => x.Value)),
            acme.Existing.Concat(bulk.Existing).GroupBy(k => k.Key).ToDictionary(g => g.Key, g => g.Sum(x => x.Value)));
    }
    else
    {
        result = await seeder.SeedAsync(tenant.Id, profile, false);
    }
    Console.WriteLine($"CRM demo seed {profile} tenant {tenantCode}: alreadySeeded={result.AlreadySeeded} created={string.Join(',', result.Created.Select(kv => $"{kv.Key}:{kv.Value}"))}");
}
await application.ShutdownAsync();
