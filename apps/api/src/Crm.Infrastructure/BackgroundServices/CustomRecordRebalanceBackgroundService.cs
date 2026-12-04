using Crm.Application.Common.Consts;
using Crm.Application.Interfaces;
using Crm.Domain.Interfaces.Repositories;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Crm.Infrastructure.BackgroundServices;

/// <summary>
/// Background worker that drains <see cref="CustomRecordRebalanceChannel"/> and compacts
/// fractional-index positions under a transactional table lock outside the synchronous HTTP request path.
/// </summary>
/// <param name="channel">The deduplicating channel of custom tables needing rank rebalancing.</param>
/// <param name="scopeFactory">The DI scope factory used to create an isolated unit of work per table.</param>
/// <param name="logger">The logger recording worker lifecycle events and failures.</param>
public sealed partial class CustomRecordRebalanceBackgroundService(
    CustomRecordRebalanceChannel channel,
    IServiceScopeFactory scopeFactory,
    ILogger<CustomRecordRebalanceBackgroundService> logger) : BackgroundService
{
    /// <inheritdoc />
    public override Task StopAsync(CancellationToken cancellationToken)
    {
        channel.Complete();
        return base.StopAsync(cancellationToken);
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        LogServiceStarting(logger);

        try
        {
            await foreach (Guid customTableId in channel.Reader.ReadAllAsync(stoppingToken))
            {
                channel.MarkDequeued(customTableId);
                await RebalanceTableSafeAsync(customTableId, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            LogServiceStopping(logger);
        }
        catch (Exception ex)
        {
            LogServiceFatalError(logger, ex);
        }
    }

    private async Task RebalanceTableSafeAsync(Guid customTableId, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var tableRepository = scope.ServiceProvider.GetRequiredService<ICustomTableRepository>();
        var positionService = scope.ServiceProvider.GetRequiredService<ICustomRecordPositionService>();

        try
        {
            await unitOfWork.BeginTransactionAsync(cancellationToken);
            await tableRepository.LockForUpdateAsync(customTableId, cancellationToken);
            await positionService.RebalanceTableAsync(customTableId, cancellationToken);
            await unitOfWork.CommitTransactionAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await TryRollbackAsync(unitOfWork, customTableId);
            throw;
        }
        catch (Exception ex)
        {
            await TryRollbackAsync(unitOfWork, customTableId);
            LogRebalanceJobFailed(logger, customTableId, ex);
        }
    }

    private async Task TryRollbackAsync(IUnitOfWork unitOfWork, Guid customTableId)
    {
        try
        {
            await unitOfWork.RollbackTransactionAsync(CancellationToken.None);
        }
        catch (Exception rollbackEx)
        {
            LogRebalanceJobFailed(logger, customTableId, rollbackEx);
        }
    }

    [LoggerMessage(
        EventId = LogEventIds.CustomRecordRebalanceServiceStarting,
        Level = LogLevel.Information,
        Message = "Custom record position rebalance background service is starting.")]
    private static partial void LogServiceStarting(ILogger logger);

    [LoggerMessage(
        EventId = LogEventIds.CustomRecordRebalanceServiceStopping,
        Level = LogLevel.Information,
        Message = "Custom record position rebalance background service is stopping.")]
    private static partial void LogServiceStopping(ILogger logger);

    [LoggerMessage(
        EventId = LogEventIds.CustomRecordRebalanceServiceFatalError,
        Level = LogLevel.Critical,
        Message = "A fatal error occurred in the custom record position rebalance background service.")]
    private static partial void LogServiceFatalError(ILogger logger, Exception exception);

    [LoggerMessage(
        EventId = LogEventIds.CustomRecordRebalanceJobFailed,
        Level = LogLevel.Error,
        Message = "Failed to rebalance custom record positions in background for table ID '{TableId}'.")]
    private static partial void LogRebalanceJobFailed(ILogger logger, Guid tableId, Exception exception);
}
