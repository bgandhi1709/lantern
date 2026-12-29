using System.Text.Json.Serialization;

namespace Lantern.Core.Constants;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CheckMark
{
    Right = 1,
    Wrong = 2,
    Unclear = 3,
}
