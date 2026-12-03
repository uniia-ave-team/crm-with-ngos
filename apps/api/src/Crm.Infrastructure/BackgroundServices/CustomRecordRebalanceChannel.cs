using System.Collections.Concurrent;
using System.Threading.Channels;
using Crm.Application.Interfaces;

namespace Crm.Infrastructure.BackgroundServices;

/// <summary>
/// Thread-safe, deduplicating in-memory <see cref="Channel{T}"/> backing <see cref="ICustomRecordRebalanceScheduler"/>
/// and consumed by <see cref="CustomRecordRebalanceBackgroundService"/>.
/// </summary>
public sealed class CustomRecordRebalanceChannel : ICustomRecordRebalanceScheduler
{
    private readonly Channel<Guid> _channel = Channel.CreateUnbounded<Guid>(
        new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false,
        });

    private readonly ConcurrentDictionary<Guid, byte> _queuedTables = new();

    /// <summary>
    /// Gets the channel reader consumed by <see cref="CustomRecordRebalanceBackgroundService"/>.
    /// </summary>
    internal ChannelReader<Guid> Reader => _channel.Reader;

    /// <inheritdoc />
    public void Schedule(Guid customTableId)
    {
        if (customTableId == Guid.Empty)
        {
            return;
        }

        if (_queuedTables.TryAdd(customTableId, 0) && !_channel.Writer.TryWrite(customTableId))
        {
            _queuedTables.TryRemove(customTableId, out _);
        }
    }

    /// <summary>
    /// Releases the deduplication marker for <paramref name="customTableId"/> right before execution
    /// so subsequent threshold crossings during an active rebalance can schedule one follow-up pass.
    /// </summary>
    /// <param name="customTableId">The custom table identifier being dequeued.</param>
    internal void MarkDequeued(Guid customTableId)
        => _queuedTables.TryRemove(customTableId, out _);

    /// <summary>
    /// Completes the channel writer during graceful shutdown.
    /// </summary>
    internal void Complete() => _channel.Writer.TryComplete();
}
