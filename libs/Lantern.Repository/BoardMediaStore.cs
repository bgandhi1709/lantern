using Azure;
using Azure.Storage.Blobs;
using Lantern.Core.Constants;
using Lantern.Core.Models;
using Lantern.Core.Repository;
using Lantern.Core.Storage;

namespace Lantern.Repository;

internal sealed class BoardMediaStore(BlobContainerClient ncert, BlobContainerClient ssc, ContentLayout layout) : IBoardMediaStore
{
    public async Task<MediaFile> ReadAsync(BoardType board, string bookId, string chapterId, string conceptId, ConceptMedia media, CancellationToken cancellationToken)
    {
        var container = board == BoardType.Ssc ? ssc : ncert;
        try
        {
            var blob = await container.GetBlobClient(layout.ConceptMediaPath(bookId, chapterId, conceptId, media)).DownloadContentAsync(cancellationToken);

            return new MediaFile(blob.Value.Content, layout.MediaContentType(media));
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
    }
}
