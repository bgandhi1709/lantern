namespace Lantern.Core.Models;

public sealed class RecallQuestion(string question, string answer, string tryAtHome)
{
    public string Question { get; } = question;

    public string Answer { get; } = answer;

    public string TryAtHome { get; } = tryAtHome;
}
