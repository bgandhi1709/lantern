using System.Text.Json.Serialization;

namespace Lantern.Core.Constants;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum AnswerKind
{
    Voice = 1,
}
