using System.Text.Json.Serialization;

namespace Lantern.Core.Constants;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CheckConfidence
{
    Low = 1,
    Medium = 2,
    High = 3,
}
