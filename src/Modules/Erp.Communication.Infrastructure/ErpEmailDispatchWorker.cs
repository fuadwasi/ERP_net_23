using Erp.Application;
using Erp.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Threading;

namespace Erp.Modules.Communication.Infrastructure;

/// <summary>
/// ABP periodic background worker adapter for the queue-only email outbox.
/// The existing SQL lease-safe EmailDispatcher remains authoritative for
/// claiming, retries, suppression, dead-lettering and metrics.
/// </summary>
public sealed class ErpEmailDispatchWorker : AsyncPeriodicBackgroundWorkerBase
{
    private readonly IConfiguration _configuration;
    private readonly EmailDispatcher _dispatcher;
    private bool _started;

    public ErpEmailDispatchWorker(
        AbpAsyncTimer timer,
        IServiceScopeFactory serviceScopeFactory,
        IConfiguration configuration,
        EmailDispatcher dispatcher)
        : base(timer, serviceScopeFactory)
    {
        _configuration = configuration;
        _dispatcher = dispatcher;
        Timer.Period = Math.Max(1000, configuration.GetValue("Communication:EmailQueue:DispatchIntervalSeconds", 60) * 1000);
    }

    public override Task StartAsync(CancellationToken cancellationToken)
    {
        _dispatcher.SetRunning(true);
        if (!_configuration.GetValue("Communication:EmailQueue:Enabled", true)) return Task.CompletedTask;
        _started = true;
        return base.StartAsync(cancellationToken);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _dispatcher.SetRunning(false);
        if (_started) await base.StopAsync(cancellationToken);
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        if (!_configuration.GetValue("Communication:EmailQueue:Enabled", true)) return;
        try
        {
            await _dispatcher.DispatchDueAsync(workerContext.CancellationToken);
        }
        catch (OperationCanceledException) when (workerContext.CancellationToken.IsCancellationRequested)
        {
        }
    }
}
