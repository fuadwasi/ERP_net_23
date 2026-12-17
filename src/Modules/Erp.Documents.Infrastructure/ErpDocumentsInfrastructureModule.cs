using Erp.Application;
using Erp.Infrastructure;
using Erp.Modules.Documents;
using Erp.Modules.Documents.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Modularity;

namespace Erp.Modules.Documents.Infrastructure;

/// <summary>
/// Documents infrastructure adapter: local document storage and document
/// metadata persistence.
/// </summary>
[DependsOn(typeof(ErpApplicationContractsModule), typeof(ErpDocumentsModule), typeof(ErpInfrastructureModule))]
public sealed class ErpDocumentsInfrastructureModule : AbpModule
{
    public const string ModuleName = "Documents.Infrastructure";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddScoped<IDocumentRepository, DocumentRepository>();
        context.Services.AddSingleton<IDocumentStorage, Erp.Infrastructure.Services.LocalDocumentStorage>();
    }
}