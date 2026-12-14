using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Lantern.Core.Constants;
using Microsoft.Azure.Cosmos;

namespace Lantern.Api.Tests.Infrastructure;

internal static class PlanSeed
{
    public const string Book = "zzbk1";
    public const string Chapter = "zzbk101";
    public const string First = "zzbk101-c1";
    public const string Second = "zzbk101-c2";

    public static JsonObject RefinedChapter() =>
        new()
        {
            ["schema_version"] = "refine-v1",
            ["chapter_id"] = Chapter,
            ["chapter_title"] = "Sharing Fairly",
            ["concepts"] = new JsonArray(
                Concept(First, "Equal shares", "Splitting a set so each person gets the same.", ("How many each?", "Three each.", "Share nine buttons among three cups."), ("What is left?", "Nothing is left.", "Count what stays on the table.")),
                Concept(Second, "Leftovers", "What remains when a set does not split evenly.", ("Why is one left?", "Seven does not split into two equal groups.", "Share seven spoons between two plates."), ("Name the leftover.", "The remainder.", "Say the word as you point."))
            ),
        };

    public static JsonObject Plan() =>
        new()
        {
            ["concepts"] = new JsonArray(
                PlanConcept(First, "video.mp4", "zzbk101-c1-q1", "zzbk101-c1-q2"),
                PlanConcept(Second, null, "zzbk101-c2-q1")
            ),
            ["check_pool"] = new JsonArray("zzbk101-c2-q2"),
        };

    public static Task PutAsync(Container content, BoardType board, int classLevel) =>
        PutAsync(content, board, classLevel, Plan(), RefinedChapter());

    public static Task PutAsync(Container content, BoardType board, int classLevel, JsonObject plan, JsonObject refined) =>
        PutAsync(content, board, classLevel, Chapter, plan, refined);

    public static async Task PutAsync(Container content, BoardType board, int classLevel, string chapter, JsonObject plan, JsonObject refined)
    {
        var classKey = ClassKey(board, classLevel);
        await UpsertAsync(content, classKey, Document($"plan:{chapter}", "plan", classKey, "plan", plan));
        if (refined is not null)
        {
            await UpsertAsync(content, classKey, Document($"chapter:{chapter}", "chapter", classKey, "refined", refined));
        }
    }

    public static Task PutAsync(Container content, BoardType board, int classLevel, string chapter, int concepts)
    {
        var ids = Enumerable.Range(1, concepts).Select(number => $"c{number}").ToList();
        var plan = ids.Select(id => (JsonNode)new JsonObject { ["concept_id"] = id, ["recall"] = new JsonArray() });
        var refined = ids.Select(id => (JsonNode)new JsonObject { ["id"] = id, ["name"] = $"Concept {id[1..]}", ["qa"] = new JsonArray() });

        return PutAsync(content, board, classLevel, chapter, new JsonObject { ["concepts"] = new JsonArray([.. plan]) }, new JsonObject { ["concepts"] = new JsonArray([.. refined]) });
    }

    public static Task RemoveAsync(Container content, BoardType board, int classLevel) => RemoveAsync(content, board, classLevel, Chapter);

    public static async Task RemoveAsync(Container content, BoardType board, int classLevel, string chapter)
    {
        var classKey = ClassKey(board, classLevel);
        foreach (var id in new[] { $"plan:{chapter}", $"chapter:{chapter}" })
        {
            using var response = await content.DeleteItemStreamAsync(id, new PartitionKey(classKey));
            if (response.StatusCode != HttpStatusCode.NotFound)
            {
                response.EnsureSuccessStatusCode();
            }
        }
    }

    private static JsonObject Concept(string id, string name, string summary, params (string Q, string A, string Try)[] qa) =>
        new()
        {
            ["id"] = id,
            ["name"] = name,
            ["summary"] = summary,
            ["qa"] = new JsonArray([.. qa.Select(entry => (JsonNode)new JsonObject { ["q"] = entry.Q, ["a"] = entry.A, ["try"] = entry.Try })]),
        };

    private static JsonObject PlanConcept(string id, string video, params string[] recall) =>
        new()
        {
            ["concept_id"] = id,
            ["explain"] = $"Explain {id}.",
            ["how_the_book_shows_it"] = $"Shown {id}.",
            ["do_it_together"] = $"Together {id}.",
            ["watch_out"] = $"Careful {id}.",
            ["parent_note"] = $"Note {id}.",
            ["quick_check"] = $"Check {id}.",
            ["recall"] = new JsonArray([.. recall.Select(entry => (JsonNode)entry)]),
            ["video"] = video,
        };

    private static JsonObject Document(string id, string kind, string classKey, string field, JsonObject body) =>
        new()
        {
            ["id"] = id,
            ["kind"] = kind,
            ["classKey"] = classKey,
            ["book"] = Book,
            ["chapter"] = Chapter,
            [field] = body,
            ["release"] = "test-release",
        };

    private static async Task UpsertAsync(Container content, string classKey, JsonObject document)
    {
        using var body = new MemoryStream(Encoding.UTF8.GetBytes(document.ToJsonString()));
        using var response = await content.UpsertItemStreamAsync(body, new PartitionKey(classKey));
        response.EnsureSuccessStatusCode();
    }

    private static string ClassKey(BoardType board, int classLevel) => $"{(board == BoardType.Ssc ? "ssc" : "cbse")}-{classLevel}";
}
