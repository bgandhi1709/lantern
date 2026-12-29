using Lantern.Core.Configuration;
using System.Globalization;
using System.Text;
using Azure.Storage.Blobs;

namespace Lantern.Api.Test.Integration.Host;

// Local Docker only. The Boards' containers in Azurite, with synthetic content shaped like the real ncert and ssc
// containers (never publisher text, ADR-0009): NCERT Classes 1 to 10, each with one built Book nbk{c}1 (Chapters 01 and 02)
// and an unbuilt Hindi Book; SSC Classes 1 to 5, each with Books sbk{c}-maths and sbk{c}-english, plus board.json, a toc
// and guidance per Book. Both carry the build leftovers a Child must never be given. Safe to run again.
internal static class LocalBoardMasters
{
    private static (string Name, string Content)[] PlanFiles(string book, string chapter) =>
    [
        ($"plans/{book}/{chapter}.plan.json", PlanJson(chapter)),
        ($"plans/{book}/{chapter}/{chapter}-c1/poster.webp", null),
        ($"plans/{book}/{chapter}/{chapter}-c1/video.mp4", null),
    ];

    private static string ContentOf(string folder, string chapter) =>
        folder switch
        {
            "refined" => RefinedJson(chapter),
            "summaries" => $$"""{"schema_version":"summary-v1","chapter_id":"{{chapter}}","summary":"A made-up chapter."}""",
            _ => null,
        };

    private static string RefinedJson(string chapter) =>
        $$"""
        {"schema_version":"refine-v1","chapter_id":"{{chapter}}","chapter_title":"Made up","concepts":[
          {"id":"{{chapter}}-c1","name":"Counting on","summary":"Adding by counting forward.","qa":[
            {"q":"What comes after four?","a":"Five.","try":"Count steps on the stairs."},
            {"q":"Count on two from six.","a":"Seven, eight.","try":"Use fingers."}]},
          {"id":"{{chapter}}-c2","name":"Counting back","summary":"Taking away by counting backward.","qa":[
            {"q":"What comes before four?","a":"Three.","try":"Walk back one step."}]}]}
        """;

    private static string PlanJson(string chapter) =>
        $$"""
        {"concepts":[
          {"concept_id":"{{chapter}}-c1","explain":"Start at a number and say the next ones.","how_the_book_shows_it":"A number line with hops.",
           "do_it_together":"Hop along tiles on the floor.","watch_out":"Do not count the start number.","parent_note":"Keep it playful.",
           "quick_check":"Count on three from five.","recall":["{{chapter}}-c1-q1"],"video":"video.mp4"},
          {"concept_id":"{{chapter}}-c2","explain":"Start at a number and say the ones before it.","how_the_book_shows_it":"Hops going left.",
           "do_it_together":"Hop back along the tiles.","watch_out":"Say each number once.","parent_note":"Go slowly.",
           "quick_check":"Count back two from nine.","recall":["{{chapter}}-c2-q1"]}],
         "check_pool":["{{chapter}}-c1-q2"]}
        """;

    public static async Task SeedAsync(BlobServiceClient blobs, StorageOptions catalog, CancellationToken cancellationToken)
    {
        var ncert = blobs.GetBlobContainerClient(catalog.NcertContainer);
        var ssc = blobs.GetBlobContainerClient(catalog.SscContainer);
        await ncert.CreateIfNotExistsAsync(cancellationToken: cancellationToken);
        await ssc.CreateIfNotExistsAsync(cancellationToken: cancellationToken);

        var ncertCatalog = new StringBuilder();
        for (var classLevel = 1; classLevel <= 10; classLevel++)
        {
            var book = $"nbk{classLevel}1";
            Entry(ncertCatalog, $$"""{"book_id":"{{book}}","grade":{{classLevel}},"medium":"English","first_chapter":1,"last_chapter":2}""");
            Entry(ncertCatalog, $$"""{"book_id":"nhi{{classLevel}}1","grade":{{classLevel}},"medium":"Hindi","first_chapter":1,"last_chapter":2}""");
            foreach (var chapter in new[] { "01", "02" })
            {
                foreach (var folder in new[] { "refined", "summaries", "text", "chapters", "drafts" })
                {
                    await PutAsync(ncert, $"{folder}/{book}/{book}{chapter}.json", ContentOf(folder, $"{book}{chapter}"), cancellationToken);
                }

                foreach (var (name, content) in PlanFiles(book, $"{book}{chapter}"))
                {
                    await PutAsync(ncert, name, content, cancellationToken);
                }
            }
        }

        var sscCatalog = new StringBuilder();
        for (var classLevel = 1; classLevel <= 5; classLevel++)
        {
            foreach (var book in new[] { $"sbk{classLevel}-maths", $"sbk{classLevel}-english" })
            {
                Entry(sscCatalog, $$"""{"board":"ssc","book_id":"{{book}}","grade":{{classLevel}},"medium":"English","first_chapter":1,"last_chapter":1}""");
                foreach (var folder in new[] { "refined", "summaries", "text", "chapters", "drafts" })
                {
                    await PutAsync(ssc, $"{folder}/{book}/{book}-01.json", ContentOf(folder, $"{book}-01"), cancellationToken);
                }

                foreach (var (name, content) in PlanFiles(book, $"{book}-01"))
                {
                    await PutAsync(ssc, name, content, cancellationToken);
                }

                await PutAsync(ssc, $"toc/{book}.json", null, cancellationToken);
                await PutAsync(ssc, $"guidance/{book}.json", null, cancellationToken);
            }
        }

        for (var classLevel = 1; classLevel <= 10; classLevel++)
        {
            await PutAsync(ncert, $"manifest/class-{classLevel}.json", NcertManifest(classLevel), cancellationToken);
        }

        for (var classLevel = 1; classLevel <= 5; classLevel++)
        {
            await PutAsync(ssc, $"manifest/class-{classLevel}.json", SscManifest(classLevel), cancellationToken);
        }

        await PutAsync(ncert, "catalog.json", $"[{ncertCatalog}]", cancellationToken);
        await PutAsync(ssc, "catalog.json", $"[{sscCatalog}]", cancellationToken);
        await PutAsync(ssc, "board.json", """{"board":"ssc","classes":[1,2,3,4,5],"medium":"English"}""", cancellationToken);
    }

    private static string NcertManifest(int classLevel) =>
        $$"""
        {"schema":"class-manifest-v1","board":"cbse","profileVersion":"cbse-v1","class":{{classLevel}},"subjects":[
          {"subjectId":"mathematics","name":"Mathematics","icon":"maths","chapterCount":2,"chapters":[
            {"chapterId":"nbk{{classLevel}}101","bookId":"nbk{{classLevel}}1","number":1,"title":"One","summary":"About one.","conceptCount":2},
            {"chapterId":"nbk{{classLevel}}102","bookId":"nbk{{classLevel}}1","number":2,"title":"Two","summary":"About two.","conceptCount":2}]}]}
        """;

    private static string SscManifest(int classLevel) =>
        $$"""
        {"schema":"class-manifest-v1","board":"ssc","profileVersion":"ssc-v2","class":{{classLevel}},"subjects":[
          {"subjectId":"mathematics","name":"Mathematics","icon":"maths","chapterCount":1,"chapters":[
            {"chapterId":"sbk{{classLevel}}-maths-01","bookId":"sbk{{classLevel}}-maths","number":1,"title":"One","summary":"About one.","conceptCount":2}]},
          {"subjectId":"english","name":"English","icon":"english","chapterCount":1,"chapters":[
            {"chapterId":"sbk{{classLevel}}-english-01","bookId":"sbk{{classLevel}}-english","number":1,"title":"One","summary":"About one.","conceptCount":2}]}]}
        """;

    private static void Entry(StringBuilder catalog, string json) => catalog.Append(catalog.Length == 0 ? string.Empty : ",").Append(json);

    private static async Task PutAsync(BlobContainerClient container, string name, string content, CancellationToken cancellationToken) =>
        await container
            .GetBlobClient(name)
            .UploadAsync(
                BinaryData.FromString(content ?? string.Create(CultureInfo.InvariantCulture, $"{name} :: {Guid.NewGuid():N}")),
                overwrite: true,
                cancellationToken
            );
}
