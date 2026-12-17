using Erp.Application;
using Erp.Infrastructure;
using Erp.Infrastructure.Persistence;
using Erp.Modules.Communication.Application;
using Erp.Modules.Communication.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Modularity;

namespace Erp.Modules.Communication.Infrastructure;

/// <summary>
/// Communication infrastructure adapters: queue-only email dispatcher,
/// provider/capture adapter, queue options/metrics and the ABP background worker.
/// </summary>
[DependsOn(
    typeof(ErpApplicationContractsModule),
    typeof(ErpInfrastructureModule),
    typeof(ErpCommunicationApplicationModule))]
public sealed class ErpCommunicationInfrastructureModule : AbpModule
{
    public const string ModuleName = "Communication.Infrastructure";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSingleton<IErpModelConfiguration, CommunicationModelConfiguration>();
        context.Services.AddScoped<IEmailProviderConfigurationRepository, EmailProviderConfigurationRepository>();
        context.Services.AddScoped<IEmailQueueRepository, EmailQueueRepository>();
        context.Services.AddScoped<IEmailDeliveryAttemptRepository, EmailDeliveryAttemptRepository>();
        context.Services.AddScoped<IEmailSuppressionRepository, EmailSuppressionRepository>();
        context.Services.AddScoped<INotificationTemplateRepository, NotificationTemplateRepository>();
        context.Services.AddScoped<INotificationMessageRepository, NotificationMessageRepository>();

        context.Services.AddSingleton<Erp.Infrastructure.Services.CaptureEmailStore>();
        context.Services.AddSingleton<IEmailQueueOptions, Erp.Infrastructure.Services.EmailQueueOptions>();
        context.Services.AddSingleton<IEmailQueueMetrics, Erp.Infrastructure.Services.EmailQueueMetrics>();
        context.Services.AddSingleton<IEmailProviderAdapter, Erp.Infrastructure.Services.CaptureEmailProviderAdapter>();
        context.Services.AddSingleton<Erp.Infrastructure.Services.EmailDispatcher>();
        context.Services.AddSingleton<IEmailDispatcher>(sp => sp.GetRequiredService<Erp.Infrastructure.Services.EmailDispatcher>());
    }

    public override async Task OnApplicationInitializationAsync(ApplicationInitializationContext context)
    {
        await context.AddBackgroundWorkerAsync<ErpEmailDispatchWorker>();
    }
}