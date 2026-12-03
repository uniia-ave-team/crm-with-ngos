using Crm.Application.Common.Consts;
using Crm.Application.Interfaces;
using Crm.Domain.Common;
using Crm.Domain.Entities;
using Crm.Domain.Exceptions;
using Crm.Domain.Interfaces.Repositories;
using Crm.Domain.Resources;
using Microsoft.Extensions.Logging;

namespace Crm.Application.Features.CustomRecords.Services;

/// <summary>
/// Implements manual row positioning (insert, drag-and-drop move, and rebalancing) for <see cref="CustomRecord"/> entities
/// using <see cref="FractionalIndex"/> ranks, pessimistic table locks, optimistic neighbor adjacency validation,
/// asynchronous background rank rebalancing once ranks exceed <see cref="FractionalIndex.RebalanceThresholdLength"/>,
/// and synchronous fallback rebalancing only if a rank would exceed <see cref="FractionalIndex.MaxColumnLength"/>.
/// </summary>
/// <param name="customTableRepository">Repository providing row-level table locks.</param>
/// <param name="customRecordRepository">Repository for reading and updating record positions.</param>
/// <param name="rebalanceScheduler">Background scheduler enqueueing asynchronous table rank compaction.</param>
/// <param name="logger">Logger recording position rebalance operations and neighbor adjacency conflicts.</param>
public sealed partial class CustomRecordPositionService(
    ICustomTableRepository customTableRepository,
    ICustomRecordRepository customRecordRepository,
    ICustomRecordRebalanceScheduler rebalanceScheduler,
    ILogger<CustomRecordPositionService> logger) : ICustomRecordPositionService
{
    /// <inheritdoc />
    public async Task<string> ComputeInsertPositionAsync(
        Guid customTableId,
        Guid? previousRecordId,
        Guid? nextRecordId,
        CancellationToken cancellationToken = default)
    {
        ValidateNeighborIds(previousRecordId, nextRecordId, movingRecordId: null);

        (string position, _) = await ComputeTargetPositionAsync(
            customTableId,
            movingRecord: null,
            previousRecordId,
            nextRecordId,
            cancellationToken);

        return position;
    }

    /// <inheritdoc />
    public async Task MoveAsync(
        Guid recordId,
        Guid? previousRecordId,
        Guid? nextRecordId,
        CancellationToken cancellationToken = default)
    {
        ValidateNeighborIds(previousRecordId, nextRecordId, movingRecordId: recordId);

        var initial = await customRecordRepository.GetPositionInfoAsync(recordId, cancellationToken)
            ?? throw new EntityNotFoundException<CustomRecord>(recordId);

        await customTableRepository.LockForUpdateAsync(initial.CustomTableId, cancellationToken);

        var record = await customRecordRepository.GetPositionInfoAsync(recordId, cancellationToken)
            ?? throw new EntityNotFoundException<CustomRecord>(recordId);

        if (previousRecordId is null && nextRecordId is null)
        {
            bool hasAfter = await customRecordRepository.HasRecordInPositionRangeAsync(
                record.CustomTableId,
                exclusiveLowerBound: record.Position,
                excludeRecordId: record.Id,
                cancellationToken: cancellationToken);

            if (!hasAfter)
            {
                return;
            }
        }

        (string newPosition, bool isNoOp) = await ComputeTargetPositionAsync(
            record.CustomTableId,
            movingRecord: record,
            previousRecordId,
            nextRecordId,
            cancellationToken);

        if (isNoOp)
        {
            return;
        }

        await customRecordRepository.UpdatePositionAsync(record.Id, newPosition, cancellationToken);
    }

    /// <inheritdoc />
    public async Task RebalanceTableAsync(Guid customTableId, CancellationToken cancellationToken = default)
    {
        var orderedIds = await customRecordRepository.GetOrderedIdsAsync(customTableId, cancellationToken);
        if (orderedIds.Count == 0)
        {
            return;
        }

        LogRebalancingPositions(logger, customTableId, orderedIds.Count);

        var compactRanks = FractionalIndex.GenerateEvenlySpaced(orderedIds.Count);
        var positionsById = new Dictionary<Guid, string>(orderedIds.Count);

        for (int i = 0; i < orderedIds.Count; i++)
        {
            positionsById[orderedIds[i]] = compactRanks[i];
        }

        await customRecordRepository.ReplaceAllPositionsAsync(customTableId, positionsById, cancellationToken);

        LogPositionsRebalanced(logger, customTableId, orderedIds.Count);
    }

    private async Task<(string Position, bool IsNoOp)> ComputeTargetPositionAsync(
        Guid customTableId,
        CustomRecordPositionInfo? movingRecord,
        Guid? previousRecordId,
        Guid? nextRecordId,
        CancellationToken cancellationToken)
    {
        var result = await ResolveAndComputeRankAsync(
            customTableId,
            movingRecord,
            previousRecordId,
            nextRecordId,
            cancellationToken);

        if (result.IsNoOp || result.Position.Length <= FractionalIndex.RebalanceThresholdLength)
        {
            return result;
        }

        if (result.Position.Length <= FractionalIndex.MaxColumnLength)
        {
            rebalanceScheduler.Schedule(customTableId);
            LogQueuedRebalance(logger, customTableId, result.Position.Length);
            return result;
        }

        await RebalanceTableAsync(customTableId, cancellationToken);

        CustomRecordPositionInfo? refreshedMoving = movingRecord is null
            ? null
            : await customRecordRepository.GetPositionInfoAsync(movingRecord.Id, cancellationToken);

        return await ResolveAndComputeRankAsync(
            customTableId,
            refreshedMoving,
            previousRecordId,
            nextRecordId,
            cancellationToken);
    }

    private async Task<(string Position, bool IsNoOp)> ResolveAndComputeRankAsync(
        Guid customTableId,
        CustomRecordPositionInfo? movingRecord,
        Guid? previousRecordId,
        Guid? nextRecordId,
        CancellationToken cancellationToken)
    {
        if (previousRecordId is null && nextRecordId is null)
        {
            string? lastPosition = await customRecordRepository.GetLastPositionAsync(customTableId, cancellationToken);
            return (FractionalIndex.Between(lastPosition, null), false);
        }

        var (prev, next) = await ResolveNeighborsAsync(customTableId, previousRecordId, nextRecordId, cancellationToken);

        await EnsureNeighborsAdjacentAsync(customTableId, prev, next, movingRecord?.Id, cancellationToken);

        return movingRecord is not null && IsAlreadyInTargetSlot(movingRecord.Position, prev?.Position, next?.Position)
            ? (movingRecord.Position, true)
            : (FractionalIndex.Between(prev?.Position, next?.Position), false);
    }

    private async Task<(CustomRecordPositionInfo? Prev, CustomRecordPositionInfo? Next)> ResolveNeighborsAsync(
        Guid customTableId,
        Guid? previousRecordId,
        Guid? nextRecordId,
        CancellationToken cancellationToken)
    {
        List<Guid> requestedIds = new(2);
        if (previousRecordId is { } prevId)
        {
            requestedIds.Add(prevId);
        }

        if (nextRecordId is { } nextId)
        {
            requestedIds.Add(nextId);
        }

        var neighbors = await customRecordRepository.GetPositionInfosByIdsAsync(
            customTableId,
            requestedIds,
            cancellationToken);

        return (
            ResolveNeighbor(neighbors, previousRecordId),
            ResolveNeighbor(neighbors, nextRecordId));
    }

    private static CustomRecordPositionInfo? ResolveNeighbor(
        IReadOnlyDictionary<Guid, CustomRecordPositionInfo> neighbors,
        Guid? neighborId)
        => neighborId is not { } expectedId
            ? null
            : neighbors.TryGetValue(expectedId, out var info)
                ? info
                : throw new EntityNotFoundException<CustomRecord>(expectedId);

    private async Task EnsureNeighborsAdjacentAsync(
        Guid customTableId,
        CustomRecordPositionInfo? prev,
        CustomRecordPositionInfo? next,
        Guid? movingRecordId,
        CancellationToken cancellationToken)
    {
        bool invertedBounds = prev is not null
            && next is not null
            && string.CompareOrdinal(prev.Position, next.Position) >= 0;

        if (!invertedBounds
            && !await customRecordRepository.HasRecordInPositionRangeAsync(
                customTableId,
                exclusiveLowerBound: prev?.Position,
                exclusiveUpperBound: next?.Position,
                excludeRecordId: movingRecordId,
                cancellationToken: cancellationToken))
        {
            return;
        }

        string errorCode = (prev, next) switch
        {
            (not null, not null) => ErrorCodes.NeighborsNoLongerAdjacent,
            (not null, null) => ErrorCodes.PreviousRecordNoLongerLast,
            _ => ErrorCodes.NextRecordNoLongerFirst,
        };

        LogPositionConflict(logger, customTableId, prev?.Id, next?.Id);
        throw new ConcurrencyConflictException(errorCode);
    }

    private static bool IsAlreadyInTargetSlot(string currentPosition, string? prevPosition, string? nextPosition)
        => (prevPosition is null || string.CompareOrdinal(prevPosition, currentPosition) < 0)
            && (nextPosition is null || string.CompareOrdinal(currentPosition, nextPosition) < 0);

    private static void ValidateNeighborIds(Guid? previousRecordId, Guid? nextRecordId, Guid? movingRecordId)
    {
        if (previousRecordId == Guid.Empty)
        {
            throw new DomainValidationException(ErrorCodes.PreviousRecordIdEmptyGuid);
        }

        if (nextRecordId == Guid.Empty)
        {
            throw new DomainValidationException(ErrorCodes.NextRecordIdEmptyGuid);
        }

        if (previousRecordId is not null && previousRecordId == nextRecordId)
        {
            throw new DomainValidationException(ErrorCodes.PreviousAndNextRecordIdsSame);
        }

        if (movingRecordId is { } selfId && (previousRecordId == selfId || nextRecordId == selfId))
        {
            throw new DomainValidationException(ErrorCodes.RecordCannotReferenceSelfAsNeighbor);
        }
    }

    [LoggerMessage(EventId = LogEventIds.RebalancingCustomRecordPositions, Level = LogLevel.Information, Message = "Rebalancing fractional positions for custom table ID '{TableId}' across {RecordCount} record(s).")]
    private static partial void LogRebalancingPositions(ILogger logger, Guid tableId, int recordCount);

    [LoggerMessage(EventId = LogEventIds.CustomRecordPositionsRebalanced, Level = LogLevel.Information, Message = "Successfully rebalanced {RecordCount} fractional position(s) for custom table ID '{TableId}'.")]
    private static partial void LogPositionsRebalanced(ILogger logger, Guid tableId, int recordCount);

    [LoggerMessage(EventId = LogEventIds.CustomRecordPositionConflict, Level = LogLevel.Warning, Message = "Neighbor adjacency conflict in custom table ID '{TableId}' for PreviousRecordId '{PreviousRecordId}' and NextRecordId '{NextRecordId}'.")]
    private static partial void LogPositionConflict(ILogger logger, Guid tableId, Guid? previousRecordId, Guid? nextRecordId);

    [LoggerMessage(EventId = LogEventIds.QueuedCustomRecordPositionRebalance, Level = LogLevel.Information, Message = "Queued background fractional position rebalance for custom table ID '{TableId}' after rank length reached {RankLength}.")]
    private static partial void LogQueuedRebalance(ILogger logger, Guid tableId, int rankLength);
}
