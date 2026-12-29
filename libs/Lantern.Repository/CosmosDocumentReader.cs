using System.Net;
using Lantern.Core.Service;
using Microsoft.Azure.Cosmos;

namespace Lantern.Repository;

internal static class CosmosDocumentReader
{
    public static async Task<StoredDocument<T>> ReadDocumentAsync<T>(this Container container, string id, PartitionKey partition, IJsonService json, CancellationToken cancellationToken)
        where T : class
    {
        using var response = await container.ReadItemStreamAsync(id, partition, cancellationToken: cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        using var reader = new StreamReader(response.Content);
        var document = json.Deserialize<T>(await reader.ReadToEndAsync(cancellationToken)) ?? throw new InvalidOperationException($"The document {id} is empty.");

        return new StoredDocument<T>(document, response.Headers.ETag);
    }
}
