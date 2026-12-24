namespace Lantern.Core.Models;

public sealed class ConceptStage(string conceptId, bool isChecked)
{
    public string ConceptId { get; } = conceptId;

    public bool Checked { get; } = isChecked;

    public static IReadOnlyList<ConceptStage> InBookOrder(IReadOnlyList<ChapterPlan.PlanConcept> concepts, AttemptProgress attempt) =>
        [.. concepts.Select(concept => new ConceptStage(concept.ConceptId, attempt?.Checked(concept.ConceptId) ?? false))];
}
