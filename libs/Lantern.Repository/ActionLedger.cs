using Lantern.Core.Actions;
using Lantern.Core.Constants;
using Lantern.Core.Repository;
using Lantern.Repository.Entities;
using Lantern.Repository.UnitOfWork;
using Microsoft.EntityFrameworkCore;

namespace Lantern.Repository;

internal sealed class ActionLedger(IUnitOfWork<ActionEntity> actions, IUnitOfWork<ActionDoneEntity> done) : IActionLedger
{
    public async Task RecordAsync(ActionMessage message, DateTimeOffset now, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);

        await actions.TryAddAsync(
            new ActionEntity
            {
                ActionType = message.Type.ToString(),
                ActionId = message.Id,
                Payload = message.Payload,
                TraceParent = message.TraceParent,
                RecordedAt = now,
                LastSentAt = now,
            },
            cancellationToken
        );
    }

    public async Task<bool> IsPendingAsync(ActionType type, string id, string subscriber, CancellationToken cancellationToken)
    {
        var actionType = type.ToString();

        return await Action(type, id).AnyAsync(cancellationToken)
            && !await done.EmptyQueryable.AnyAsync(row => row.ActionType == actionType && row.ActionId == id && row.Subscriber == subscriber, cancellationToken);
    }

    public Task MarkSentAsync(ActionType type, string id, DateTimeOffset now, CancellationToken cancellationToken) =>
        actions.UpdateAsync(Action(type, id), row => row.SetProperty(action => action.ConfirmedAt, now).SetProperty(action => action.LastSentAt, now), cancellationToken);

    public async Task<IReadOnlyList<ActionMessage>> ResendableAsync(
        DateTimeOffset unconfirmedBefore,
        DateTimeOffset confirmedBefore,
        CancellationToken cancellationToken
    )
    {
        var rows = await Unfinished()
            .Where(action => action.ConfirmedAt == null ? action.LastSentAt <= unconfirmedBefore : action.LastSentAt <= confirmedBefore)
            .ToListAsync(cancellationToken);

        return [.. rows.Select(row => new ActionMessage(row.ActionId, Enum.Parse<ActionType>(row.ActionType), row.Payload, row.TraceParent))];
    }

    public async Task MarkDoneAsync(ActionType type, string id, string subscriber, CancellationToken cancellationToken)
    {
        if (await Action(type, id).AnyAsync(cancellationToken))
        {
            await done.TryAddAsync(new ActionDoneEntity { ActionType = type.ToString(), ActionId = id, Subscriber = subscriber }, cancellationToken);
        }
    }

    public Task ExpireDoneAsync(DateTimeOffset recordedBefore, CancellationToken cancellationToken) =>
        actions.RemoveAsync(
            actions.EmptyQueryable.Where(action =>
                action.RecordedAt <= recordedBefore && done.EmptyQueryable.Any(row => row.ActionType == action.ActionType && row.ActionId == action.ActionId)
            ),
            cancellationToken
        );

    private IQueryable<ActionEntity> Action(ActionType type, string id)
    {
        var actionType = type.ToString();

        return actions.EmptyQueryable.Where(action => action.ActionType == actionType && action.ActionId == id);
    }

    private IQueryable<ActionEntity> Unfinished() =>
        actions.EmptyQueryable.Where(action => !done.EmptyQueryable.Any(row => row.ActionType == action.ActionType && row.ActionId == action.ActionId));
}
