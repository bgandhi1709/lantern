using Microsoft.Extensions.Internal;

namespace Lantern.Api.Tests.Infrastructure;

internal sealed class StoppedClock : ISystemClock
{
    public DateTimeOffset UtcNow { get; set; } = DateTimeOffset.UtcNow;
}
