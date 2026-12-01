using Azure.Storage.Blobs;

namespace Lantern.Api.Test.Integration.E2E;

internal static class LocalWorkspace
{
    private const string AzuriteBlobs =
        "DefaultEndpointsProtocol=http;AccountName=devstoreaccount1;"
        + "AccountKey=Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw==;"
        + "BlobEndpoint=http://127.0.0.1:10000/devstoreaccount1;";

    public static BlobContainerClient Container { get; } = new BlobServiceClient(AzuriteBlobs).GetBlobContainerClient("family");

    public static async Task<BlobClient> PlantAsync(Guid familyId, Guid childId)
    {
        await Container.CreateIfNotExistsAsync();
        var blob = Container.GetBlobClient($"{familyId:D}/{childId:D}/media/sample.bin");
        await blob.UploadAsync(BinaryData.FromString("{}"), overwrite: true);

        return blob;
    }
}
