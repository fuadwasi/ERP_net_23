using Erp.DbMigrator;
using Erp.Infrastructure;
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
await application.ShutdownAsync();
