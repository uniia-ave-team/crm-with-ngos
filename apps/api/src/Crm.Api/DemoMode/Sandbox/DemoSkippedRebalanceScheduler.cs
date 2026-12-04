using Crm.Application.Interfaces;

namespace Crm.Api.DemoMode.Sandbox;

/// <summary>
/// Demo mode replacement for the background compaction of custom record positions. The background worker
/// runs outside any sandbox, so it would compact the table in the shared demo database instead of the
/// visitor's copy (or fail on a table the visitor created). Without it, a sandbox's positions are still
/// compacted, synchronously, once they outgrow their column.
/// </summary>
public sealed class DemoSkippedRebalanceScheduler : ICustomRecordRebalanceScheduler
{
    /// <inheritdoc />
    public void Schedule(Guid customTableId)
    {
    }
}
