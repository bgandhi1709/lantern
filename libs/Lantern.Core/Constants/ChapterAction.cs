using System.Text.Json.Serialization;

namespace Lantern.Core.Constants;

public enum ChapterAction
{
    [JsonStringEnumMemberName("plan")]
    Plan,

    [JsonStringEnumMemberName("continue")]
    Continue,

    [JsonStringEnumMemberName("open-plan")]
    OpenPlan,
}
