using System.Diagnostics;
using Lantern.Api.Logging;
using Lantern.Core.Actions;
using Lantern.Core.Configuration;
using Lantern.Core.Repository;
using Microsoft.Extensions.Options;

namespace Lantern.Api.Services;

internal sealed class PendingActionResender(
    IServiceScopeFactory scopes,
    IOptions<ActionOptions> options,
    TimeProvider clock,
    ILogger<PendingActionResender> logger
) : BackgroundService
{
    public const string ActivitySourceName = "Lantern.Api";

    private const int MaxParallelSends = 8;

    private static readonly ActivitySource Source = new(ActivitySourceName);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await RunOnceAsync(stoppingToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Log.ActionResendFailed(logger, ex.GetType().Name);
        }
    }

    internal async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        IReadOnlyList<ActionMessage> resendable;
        await using (var scope = scopes.CreateAsyncScope())
        {
            var ledger = scope.ServiceProvider.GetRequiredService<IActionLedger>();
            await ledger.ExpireDoneAsync(now - options.Value.DoneExpiry, cancellationToken);
            resendable = await ledger.ResendableAsync(now - options.Value.ResendAfter, now - options.Value.ResendConfirmedAfter, cancellationToken);
        }

        await Parallel.ForEachAsync(
            resendable,
            new ParallelOptions { MaxDegreeOfParallelism = MaxParallelSends, CancellationToken = cancellationToken },
            async (message, token) =>
            {
                ActivityLink[] links = ActivityContext.TryParse(message.TraceParent, null, out var original) ? [new ActivityLink(original)] : [];
                using var activity = Source.StartActivity("ResendAction", ActivityKind.Internal, parentContext: default, links: links);

                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IActionPublisher>().SendAsync(message, token);
            }
        );
    }
}
