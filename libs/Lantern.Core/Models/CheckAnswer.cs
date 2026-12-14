namespace Lantern.Core.Models;

public sealed class CheckAnswer
{
    public string ConceptId { get; set; }

    public int QuestionNumber { get; set; }

    public bool IsRight { get; set; }
}
