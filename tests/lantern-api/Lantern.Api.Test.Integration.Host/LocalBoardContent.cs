using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Azure;
using Azure.Storage.Blobs;
using Lantern.Core.Configuration;
using Lantern.Core.Constants;
using Lantern.Core.Storage;
using Microsoft.Azure.Cosmos;

namespace Lantern.Api.Test.Integration.Host;

internal static class LocalBoardContent
{
    private const int HighestClass = 10;
    private static readonly TimeSpan EmulatorStartTimeout = TimeSpan.FromSeconds(90);
    private static readonly TimeSpan EmulatorPollInterval = TimeSpan.FromSeconds(1);

    public static async Task LoadAsync(BlobServiceClient blobs, StorageOptions catalog, CosmosClient cosmos, CosmosOptions options, ContentLayout layout, CancellationToken cancellationToken)
    {
        var content = await CreateContainersAsync(cosmos, options, cancellationToken);

        await LoadBoardAsync(blobs.GetBlobContainerClient(catalog.NcertContainer), BoardType.Cbse, content, layout, cancellationToken);
        await LoadBoardAsync(blobs.GetBlobContainerClient(catalog.SscContainer), BoardType.Ssc, content, layout, cancellationToken);
    }

    private static async Task<Container> CreateContainersAsync(CosmosClient cosmos, CosmosOptions options, CancellationToken cancellationToken)
    {
        var deadline = DateTimeOffset.UtcNow.Add(EmulatorStartTimeout);
        while (true)
        {
            try
            {
                Database database = await cosmos.CreateDatabaseIfNotExistsAsync(options.Database, cancellationToken: cancellationToken);

                await database.CreateContainerIfNotExistsAsync(options.ChecksContainer, "/childId", cancellationToken: cancellationToken);

                return await database.CreateContainerIfNotExistsAsync(options.ContentContainer, "/classKey", cancellationToken: cancellationToken);
            }
            catch (Exception ex) when (DateTimeOffset.UtcNow < deadline && ex is HttpRequestException or CosmosException)
            {
                await Task.Delay(EmulatorPollInterval, cancellationToken);
            }
        }
    }

    private static async Task LoadBoardAsync(BlobContainerClient master, BoardType board, Container content, ContentLayout layout, CancellationToken cancellationToken)
    {
        for (var classLevel = 1; classLevel <= HighestClass; classLevel++)
        {
            var classKey = layout.ClassKey(board, classLevel);
            JsonNode manifest;
            try
            {
                var blob = await master.GetBlobClient(layout.MasterClassManifest(classLevel)).DownloadContentAsync(cancellationToken);
                manifest = JsonNode.Parse(blob.Value.Content.ToString());
            }
            catch (RequestFailedException ex) when (ex.Status == (int)HttpStatusCode.NotFound)
            {
                continue;
            }

            foreach (var chapter in manifest!["subjects"]!.AsArray().SelectMany(subject => subject!["chapters"]!.AsArray()))
            {
                await LoadChapterAsync(master, content, classKey, (string)chapter!["bookId"]!, (string)chapter["chapterId"]!, cancellationToken);
            }

            var document = new JsonObject
            {
                ["id"] = layout.ClassDocumentId(classKey),
                ["kind"] = "class",
                ["classKey"] = classKey,
                ["manifest"] = manifest,
                ["release"] = "local",
            };
            await UpsertAsync(content, classKey, document, cancellationToken);
        }
    }

    private static async Task LoadChapterAsync(BlobContainerClient master, Container content, string classKey, string book, string chapter, CancellationToken cancellationToken)
    {
        var refined = await JsonOfAsync(master, $"refined/{book}/{chapter}.json", cancellationToken);
        var summary = await JsonOfAsync(master, $"summaries/{book}/{chapter}.json", cancellationToken);
        var plan = await JsonOfAsync(master, $"plans/{book}/{chapter}.plan.json", cancellationToken);

        await UpsertAsync(content, classKey, Document($"chapter:{chapter}", "chapter", classKey, book, chapter, ("refined", refined), ("summary", summary)), cancellationToken);
        await UpsertAsync(content, classKey, Document($"plan:{chapter}", "plan", classKey, book, chapter, ("plan", plan)), cancellationToken);
    }

    private static JsonObject Document(string id, string kind, string classKey, string book, string chapter, params (string Field, JsonNode Body)[] fields)
    {
        var document = new JsonObject
        {
            ["id"] = id,
            ["kind"] = kind,
            ["classKey"] = classKey,
            ["book"] = book,
            ["chapter"] = chapter,
            ["release"] = "local",
        };
        foreach (var (field, body) in fields)
        {
            document[field] = body;
        }

        return document;
    }

    private static async Task<JsonNode> JsonOfAsync(BlobContainerClient master, string name, CancellationToken cancellationToken) =>
        JsonNode.Parse((await master.GetBlobClient(name).DownloadContentAsync(cancellationToken)).Value.Content.ToString());

    private static async Task UpsertAsync(Container content, string classKey, JsonObject document, CancellationToken cancellationToken)
    {
        using var body = new MemoryStream(Encoding.UTF8.GetBytes(document.ToJsonString()));
        using var response = await content.UpsertItemStreamAsync(body, new PartitionKey(classKey), cancellationToken: cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
