using System.Globalization;
using Microsoft.Azure.Cosmos;

namespace Lantern.Api.Tests.Infrastructure;

public sealed class CosmosFixture : IAsyncLifetime, IDisposable
{
    public const string EmulatorKey = "C2y6yDjf5/R+ob0N8A7Cgv30VRDJIWEHLM+4QDU5DE2nQ9nDuVTqobD4b8mGGyPMbIZnqyMsEcaGQy67XIw/Jw==";

    private readonly string name = $"lantern-cosmos-test-{Guid.NewGuid():N}";
    private CosmosClient client;

    public string Endpoint { get; private set; } = string.Empty;

    public Container Content { get; private set; }

    public Container Checks { get; private set; }

    public IReadOnlyDictionary<string, string> Settings =>
        new Dictionary<string, string> { ["Cosmos:Endpoint"] = Endpoint, ["Cosmos:Key"] = EmulatorKey };

    public async ValueTask InitializeAsync()
    {
        var port = LocalStack.FreeTcpPort();
        Endpoint = string.Create(CultureInfo.InvariantCulture, $"http://127.0.0.1:{port}/");

        await LocalStack.DockerAsync("run", "-d", "--rm", "--name", name, "-e", "PROTOCOL=http", "-p", $"127.0.0.1:{port}:8081", LocalStack.Image("mcr.microsoft.com/cosmosdb/"));

        client = new CosmosClient(Endpoint, EmulatorKey, new CosmosClientOptions { ConnectionMode = ConnectionMode.Gateway, LimitToEndpoint = true });
        Content = await CreateContentAsync();
        Checks = await client.GetDatabase(TestSettings.CosmosDatabase).CreateContainerIfNotExistsAsync(TestSettings.CosmosChecksContainer, "/childId");
    }

    public ValueTask DisposeAsync()
    {
        Dispose();
        return ValueTask.CompletedTask;
    }

    public void Dispose()
    {
        client?.Dispose();
        client = null;
        LocalStack.RemoveContainer(name);
    }

    private async Task<Container> CreateContentAsync()
    {
        var deadline = DateTimeOffset.UtcNow.AddSeconds(90);

        while (true)
        {
            try
            {
                Database database = await client.CreateDatabaseIfNotExistsAsync(TestSettings.CosmosDatabase);

                return await database.CreateContainerIfNotExistsAsync(TestSettings.CosmosContentContainer, "/classKey");
            }
            catch (Exception ex) when (DateTimeOffset.UtcNow < deadline && ex is HttpRequestException or CosmosException)
            {
                await Task.Delay(500);
            }
        }
    }
}
