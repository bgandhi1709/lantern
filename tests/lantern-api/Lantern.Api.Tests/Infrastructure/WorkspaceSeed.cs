using Azure.Storage.Blobs;

namespace Lantern.Api.Tests.Infrastructure;

internal static class WorkspaceSeed
{
    public static string BlobOf(Guid familyId, Guid childId, string name = "media/sample.bin") => $"{familyId:D}/{childId:D}/{name}";

    public static async Task PutAsync(BlobContainerClient container, Guid familyId, Guid childId, string name = "media/sample.bin")
    {
        await container.CreateIfNotExistsAsync();
        await container.GetBlobClient(BlobOf(familyId, childId, name)).UploadAsync(BinaryData.FromString("{}"), overwrite: true);
    }
}
