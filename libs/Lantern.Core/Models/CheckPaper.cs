using Lantern.Core.Constants;

namespace Lantern.Core.Models;

public sealed class CheckPaper
{
    public Guid CheckId { get; set; }

    public Guid ChildId { get; set; }

    public CreatedSection Created { get; set; }

    public AnsweredSection Answered { get; set; }

    public AssessedSection Assessed { get; set; }

    public ReviewedSection Reviewed { get; set; }

    public CheckStep Step =>
        Reviewed is not null ? CheckStep.Locked
        : Assessed is not null ? CheckStep.Assessed
        : Answered is not null ? CheckStep.Answered
        : CheckStep.Created;

    public sealed class CreatedSection
    {
        public string Model { get; set; }

        public string PromptVersion { get; set; }

        public CheckDifficulty Difficulty { get; set; }

        public IReadOnlyList<Question> Questions { get; set; } = [];
    }

    public sealed class Question
    {
        public int Number { get; set; }

        public string ConceptId { get; set; }

        public string Text { get; set; }

        public string ExpectedAnswer { get; set; }

        public IReadOnlyList<string> SourceQaIds { get; set; } = [];
    }

    public sealed class AnsweredSection
    {
        public IReadOnlyList<Answer> Answers { get; set; } = [];
    }

    public sealed class Answer
    {
        public int QuestionNumber { get; set; }

        public AnswerKind Kind { get; set; }

        public string Transcript { get; set; }
    }

    public sealed class AssessedSection
    {
        public string Model { get; set; }

        public IReadOnlyList<Mark> Marks { get; set; } = [];

        public Score Score { get; set; }
    }

    public sealed class Mark
    {
        public int QuestionNumber { get; set; }

        public CheckMark AssessedAs { get; set; }

        public CheckConfidence Confidence { get; set; }

        public string Matched { get; set; }

        public string Note { get; set; }
    }

    public sealed class ReviewedSection
    {
        public IReadOnlyList<Override> Overrides { get; set; } = [];

        public Score Score { get; set; }
    }

    public sealed class Score
    {
        public int Right { get; set; }

        public int OutOf { get; set; }
    }

    public sealed class Override
    {
        public int QuestionNumber { get; set; }

        public CheckMark MarkedAs { get; set; }
    }
}
