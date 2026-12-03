using Crm.Infrastructure.BackgroundServices;
using Shouldly;

namespace Crm.Infrastructure.Tests.Services;

/// <summary>
/// Unit tests for <see cref="CustomRecordRebalanceChannel"/> verifying deduplication and re-scheduling semantics.
/// </summary>
public class CustomRecordRebalanceChannelTests
{
    [Fact]
    public async Task ScheduleShouldDeduplicatePendingTableIdsAndAllowRescheduleAfterDequeue()
    {
        var channel = new CustomRecordRebalanceChannel();
        var tableA = Guid.CreateVersion7();
        var tableB = Guid.CreateVersion7();

        channel.Schedule(Guid.Empty);
        channel.Schedule(tableA);
        channel.Schedule(tableA);
        channel.Schedule(tableB);

        var first = await channel.Reader.ReadAsync(TestContext.Current.CancellationToken);
        first.ShouldBe(tableA);
        channel.MarkDequeued(tableA);

        var second = await channel.Reader.ReadAsync(TestContext.Current.CancellationToken);
        second.ShouldBe(tableB);
        channel.MarkDequeued(tableB);

        // No duplicate third entry was queued before dequeue.
        channel.Reader.TryRead(out _).ShouldBeFalse();

        // After MarkDequeued, tableA can be scheduled again.
        channel.Schedule(tableA);
        var third = await channel.Reader.ReadAsync(TestContext.Current.CancellationToken);
        third.ShouldBe(tableA);

        channel.Complete();
        (await channel.Reader.WaitToReadAsync(TestContext.Current.CancellationToken)).ShouldBeFalse();
    }
}
