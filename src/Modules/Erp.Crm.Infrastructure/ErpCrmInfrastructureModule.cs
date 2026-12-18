using Erp.Application;
using Erp.Infrastructure;
using Erp.Infrastructure.Persistence;
using Erp.Modules.Crm.Application;
using Erp.Modules.Crm.Infrastructure.Pdf;
using Erp.Modules.Crm.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Modularity;

namespace Erp.Modules.Crm.Infrastructure;

[DependsOn(
    typeof(ErpApplicationContractsModule),
    typeof(ErpCrmModule),
    typeof(ErpCrmApplicationModule),
    typeof(ErpInfrastructureModule))]
public sealed class ErpCrmInfrastructureModule : AbpModule
{
    public const string ModuleName = "Crm.Infrastructure";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSingleton<IErpModelConfiguration, CrmModelConfiguration>();
        context.Services.AddScoped<ICrmCustomerRepository, CrmCustomerRepository>();
        context.Services.AddScoped<ICrmProductRepository, CrmProductRepository>();
        context.Services.AddScoped<ICrmPriceListRepository, CrmPriceListRepository>();
        context.Services.AddScoped<ICrmSalespersonRepository, CrmSalespersonRepository>();
        context.Services.AddScoped<ICrmDealRepository, CrmDealRepository>();
        context.Services.AddScoped<ICrmQuotationRepository, CrmQuotationRepository>();
        context.Services.AddScoped<ICrmIdempotencyRepository, CrmIdempotencyRepository>();
        context.Services.AddScoped<ICrmNoticeLogRepository, CrmNoticeLogRepository>();
        context.Services.AddScoped<ICrmSettingsRepository, CrmSettingsRepository>();
        context.Services.AddScoped<CrmService>();
        context.Services.AddScoped<ICrmPdfRenderer, CrmPdfRenderer>();
        context.Services.AddSingleton<CrmExpiryJob>();
        context.Services.AddHostedService(sp => sp.GetRequiredService<CrmExpiryJob>());
        context.Services.AddScoped<CrmDemoDataSeeder>();
        context.Services.AddScoped<IBulkImportTypeHandler, CrmCustomerImportHandler>();
        context.Services.AddScoped<IBulkImportTypeHandler, CrmProductImportHandler>();
        context.Services.AddScoped<IBulkImportTypeHandler, CrmPriceListItemImportHandler>();
        context.Services.AddScoped<IBulkImportTypeHandler, CrmSalespersonImportHandler>();
    }
}
