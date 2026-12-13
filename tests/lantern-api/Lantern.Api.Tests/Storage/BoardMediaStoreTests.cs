using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Lantern.Api.Tests.Infrastructure;
using Lantern.Core.Constants;
using Lantern.Repository;

namespace Lantern.Api.Tests.Storage;

[Collection(ApiCollection.Name)]
public sealed class BoardMediaStoreTests(AzuriteFixture azurite)
{
    private readonly BlobContainerClient ncert = azurite.CreateBlobClient().GetBlobContainerClient($"ncert{Guid.NewGuid():N}");
    private readonly BlobContainerClient ssc = azurite.CreateBlobClient().GetBlobContainerClient($"ssc{Guid.NewGuid():N}");

    private BoardMediaStore Store => new(ncert, ssc, TestServices.Layout);

    [Theory]
    [InlineData(ConceptMedia.Video, "video.mp4", "video/mp4")]
    [InlineData(ConceptMedia.Poster, "poster.webp", "image/webp")]
    public async Task ReadAsync_AFileTheBoardHolds_ReturnsItsBytesAndType(ConceptMedia media, string fileName, string contentType)
    {
        await PutAsync(ssc, $"plans/zzbk1/zzbk101/zzbk101-c1/{fileName}", "ssc bytes");

        var file = await Store.ReadAsync(BoardType.Ssc, "zzbk1", "zzbk101", "zzbk101-c1", media, CancellationToken.None);

        Assert.Equal(("ssc bytes", contentType), (file.Content.ToString(), file.ContentType));
    }

    [Fact]
    public async Task ReadAsync_ReadsOnlyItsOwnBoardsContainer()
    {
        await PutAsync(ncert, "plans/zzbk1/zzbk101/zzbk101-c1/video.mp4", "ncert bytes");
        await ssc.CreateIfNotExistsAsync();

        Assert.Equal("ncert bytes", (await Store.ReadAsync(BoardType.Cbse, "zzbk1", "zzbk101", "zzbk101-c1", ConceptMedia.Video, CancellationToken.None)).Content.ToString());
        Assert.Null(await Store.ReadAsync(BoardType.Ssc, "zzbk1", "zzbk101", "zzbk101-c1", ConceptMedia.Video, CancellationToken.None));
    }

    [Fact]
    public async Task ReadAsync_AFileThatIsNotThere_IsNull()
    {
        await ncert.CreateIfNotExistsAsync();

        Assert.Null(await Store.ReadAsync(BoardType.Cbse, "zzbk1", "zzbk101", "zzbk101-c2", ConceptMedia.Poster, CancellationToken.None));
    }

    private static async Task PutAsync(BlobContainerClient container, string name, string text)
    {
        await container.CreateIfNotExistsAsync(PublicAccessType.None);
        await container.GetBlobClient(name).UploadAsync(BinaryData.FromString(text), overwrite: true);
    }
}
