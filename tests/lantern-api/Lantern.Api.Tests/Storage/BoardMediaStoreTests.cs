using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Lantern.Api.Tests.Infrastructure;
using Lantern.Core.Constants;
using Lantern.Core.Exceptions;
using Lantern.Core.Models;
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

        var file = await Store.ReadAsync(Media(BoardType.Ssc, "zzbk101-c1", media), CancellationToken.None);

        Assert.Equal(("ssc bytes", contentType), (await TextOf(file), file.ContentType));
    }

    [Fact]
    public async Task ReadAsync_ReadsOnlyItsOwnBoardsContainer()
    {
        await PutAsync(ncert, "plans/zzbk1/zzbk101/zzbk101-c1/video.mp4", "ncert bytes");
        await ssc.CreateIfNotExistsAsync();

        Assert.Equal("ncert bytes", await TextOf(await Store.ReadAsync(Media(BoardType.Cbse, "zzbk101-c1", ConceptMedia.Video), CancellationToken.None)));
        await AssertMissingAsync(Media(BoardType.Ssc, "zzbk101-c1", ConceptMedia.Video));
    }

    [Fact]
    public async Task ReadAsync_AFileThatIsNotThere_IsMediaNotFound()
    {
        await ncert.CreateIfNotExistsAsync();

        await AssertMissingAsync(Media(BoardType.Cbse, "zzbk101-c2", ConceptMedia.Poster));
    }

    private static ConceptMediaRef Media(BoardType board, string conceptId, ConceptMedia media) => new(board, "zzbk1", "zzbk101", conceptId, media);

    private static async Task<string> TextOf(MediaFile file)
    {
        await using var content = file.Content;
        using var reader = new StreamReader(content);

        return await reader.ReadToEndAsync();
    }

    private async Task AssertMissingAsync(ConceptMediaRef media) =>
        Assert.Equal(
            LanternErrorCode.MediaNotFound,
            (await Assert.ThrowsAsync<LanternException>(() => Store.ReadAsync(media, CancellationToken.None))).Code
        );

    private static async Task PutAsync(BlobContainerClient container, string name, string text)
    {
        await container.CreateIfNotExistsAsync(PublicAccessType.None);
        await container.GetBlobClient(name).UploadAsync(BinaryData.FromString(text), overwrite: true);
    }
}
