using Erp.Application;
using Erp.Modules.Documents;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Modularity;

namespace Erp.Modules.Documents.Infrastructure;

/// <summary>
/// Documents infrastructure adapter: local document storage.
/// </summary>
[DependsOn(typeof(ErpApplicationContractsModule), typeof(ErpDocumentsModule))]
public sealed class ErpDocumentsInfrastructureModule : AbpModule
{
    public const string ModuleName = "Documents.Infrastructure";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSingleton<IDocumentStorage, Erp.Infrastructure.Services.LocalDocumentStorage>();
    }
}