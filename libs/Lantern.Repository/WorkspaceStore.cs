using Azure.Storage.Blobs.Models;
using Azure.Storage.Blobs;
using Azure;
using Lantern.Core.Repository;
using Lantern.Core.Storage;

namespace Lantern.Repository;

internal sealed class WorkspaceStore(BlobContainerClient container, ContentLayout layout) : IWorkspaceStore
{
    private const int MaxParallelDeletes = 16;

    // The prefix comes from the ids alone, and the slash keeps it from matching a longer path.
    public Task RemoveAsync(Guid familyId, Guid childId, CancellationToken cancellationToken) =>
        RemovePrefixAsync(layout.ChildFolder(familyId, childId), cancellationToken);

    public Task RemoveFamilyAsync(Guid familyId, CancellationToken cancellationToken) =>
        RemovePrefixAsync(layout.FamilyFolder(familyId), cancellationToken);

    private static bool IsContainerMissing(RequestFailedException ex) => ex.ErrorCode == BlobErrorCode.ContainerNotFound;

    private async Task RemovePrefixAsync(string prefix, CancellationToken cancellationToken)
    {
        try
        {
            await Parallel.ForEachAsync(
                container.GetBlobsAsync(BlobTraits.None, BlobStates.None, prefix, cancellationToken),
                new ParallelOptions { MaxDegreeOfParallelism = MaxParallelDeletes, CancellationToken = cancellationToken },
                async (blob, token) => await container.DeleteBlobIfExistsAsync(blob.Name, cancellationToken: token)
            );
        }
        catch (RequestFailedException ex) when (IsContainerMissing(ex))
        {
        }
    }
}
