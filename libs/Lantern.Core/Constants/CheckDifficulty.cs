using System.Text.Json.Serialization;

namespace Lantern.Core.Constants;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CheckDifficulty
{
    Easy = 1,
    Standard = 2,
    Hard = 3,
}
