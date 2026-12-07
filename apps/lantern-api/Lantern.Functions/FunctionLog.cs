using Microsoft.Extensions.Logging;

namespace Lantern.Functions;

// Only ids and error types are logged, never a name or any text a Parent entered.
internal static partial class FunctionLog
{
    [LoggerMessage(EventId = 2000, Level = LogLevel.Information, Message = "Removed the workspace of child {ChildId} of family {FamilyId}")]
    internal static partial void WorkspaceRemoved(ILogger logger, Guid familyId, Guid childId);

    [LoggerMessage(EventId = 2020, Level = LogLevel.Information, Message = "Erased family {FamilyId}")]
    internal static partial void FamilyErased(ILogger logger, Guid familyId);
}
