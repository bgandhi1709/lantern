using System.Text.Json.Serialization;

namespace Lantern.Repository.Documents;

internal sealed class PlanConceptFile
{
    [JsonPropertyName("concept_id")]
    public string ConceptId { get; set; }

    public string Explain { get; set; }

    [JsonPropertyName("how_the_book_shows_it")]
    public string HowTheBookShowsIt { get; set; }

    [JsonPropertyName("do_it_together")]
    public string DoItTogether { get; set; }

    [JsonPropertyName("watch_out")]
    public string WatchOut { get; set; }

    [JsonPropertyName("parent_note")]
    public string ParentNote { get; set; }

    [JsonPropertyName("quick_check")]
    public string QuickCheck { get; set; }

    public List<string> Recall { get; set; } = [];

    public string Video { get; set; }
}
