using Azure;
using Azure.Storage.Blobs;
using Lantern.Core.Constants;
using Lantern.Core.Exceptions;
using Lantern.Core.Models;
using Lantern.Core.Repository;
using Lantern.Core.Storage;

namespace Lantern.Repository;

internal sealed class BoardMediaStore(BlobContainerClient ncert, BlobContainerClient ssc, ContentLayout layout) : IBoardMediaStore
{
    private readonly Dictionary<BoardType, BlobContainerClient> containers = new() { [BoardType.Cbse] = ncert, [BoardType.Ssc] = ssc };

    public async Task<MediaFile> ReadAsync(ConceptMediaRef media, CancellationToken cancellationToken)
    {
        var blob = containers[media.Board].GetBlobClient(layout.ConceptMediaPath(media));
        try
        {
            return new MediaFile(await blob.OpenReadAsync(cancellationToken: cancellationToken), layout.MediaContentType(media.Media));
        }
        catch (RequestFailedException ex) when (IsMissing(ex))
        {
            throw new LanternException(LanternErrorCode.MediaNotFound);
        }
    }

    private static bool IsMissing(RequestFailedException ex) => ex.Status == 404;
}
