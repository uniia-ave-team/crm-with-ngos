namespace Crm.Application.Interfaces;

/// <summary>
/// Non-blocking scheduler that enqueues asynchronous fractional-index position rebalancing
/// for custom tables whose rank strings have grown past <see cref="Domain.Common.FractionalIndex.RebalanceThresholdLength"/>.
/// </summary>
public interface ICustomRecordRebalanceScheduler
{
    /// <summary>
    /// Schedules <paramref name="customTableId"/> for background rebalancing (deduplicating already-queued table IDs).
    /// </summary>
    /// <param name="customTableId">The unique identifier of the custom table to rebalance.</param>
    void Schedule(Guid customTableId);
}
