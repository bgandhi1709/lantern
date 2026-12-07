using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Lantern.Repository;
using Lantern.Api.Tests.Infrastructure;

namespace Lantern.Api.Tests.Storage;

[Collection(ApiCollection.Name)]
public sealed class WorkspaceStoreTests(AzuriteFixture azurite)
{
    private readonly BlobContainerClient container = azurite.CreateBlobClient().GetBlobContainerClient($"family{Guid.NewGuid():N}");

    private WorkspaceStore Store => new(container, TestServices.Layout);

    [Fact]
    public async Task RemoveAsync_RemovesEverythingOfThatChildAndNothingElse()
    {
        var familyId = Guid.NewGuid();
        var child = Guid.NewGuid();
        var sibling = Guid.NewGuid();
        var otherFamily = Guid.NewGuid();
        await WorkspaceSeed.PutAsync(container, familyId, child, "5/class.json");
        await WorkspaceSeed.PutAsync(container, familyId, child, "6/notes/page.txt");
        await WorkspaceSeed.PutAsync(container, familyId, sibling);
        await WorkspaceSeed.PutAsync(container, otherFamily, child);
        await container.GetBlobClient($"{familyId:D}/manifest.json").UploadAsync(BinaryData.FromString("{}"));

        await Store.RemoveAsync(familyId, child, CancellationToken.None);

        Assert.Empty(await BlobsUnder($"{familyId:D}/{child:D}/"));
        Assert.True(await container.GetBlobClient(WorkspaceSeed.BlobOf(familyId, sibling)).ExistsAsync());
        Assert.True(await container.GetBlobClient(WorkspaceSeed.BlobOf(otherFamily, child)).ExistsAsync());
        Assert.True(await container.GetBlobClient($"{familyId:D}/manifest.json").ExistsAsync());
    }

    [Fact]
    public async Task RemoveAsync_Repeated_Succeeds()
    {
        var familyId = Guid.NewGuid();
        var child = Guid.NewGuid();
        await WorkspaceSeed.PutAsync(container, familyId, child);

        await Store.RemoveAsync(familyId, child, CancellationToken.None);
        await Store.RemoveAsync(familyId, child, CancellationToken.None);

        Assert.Empty(await BlobsUnder($"{familyId:D}/"));
    }

    [Fact]
    public async Task RemoveAsync_WhenTheContainerWasNeverCreated_Succeeds()
    {
        var neverCreated = azurite.CreateBlobClient().GetBlobContainerClient($"family{Guid.NewGuid():N}");

        await new WorkspaceStore(neverCreated, TestServices.Layout).RemoveAsync(Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None);
    }

    [Fact]
    public async Task RemoveAsync_WithManyBlobs_RemovesAll()
    {
        var familyId = Guid.NewGuid();
        var child = Guid.NewGuid();
        foreach (var n in Enumerable.Range(0, 40))
        {
            await WorkspaceSeed.PutAsync(container, familyId, child, $"5/f{n}.txt");
        }

        await Store.RemoveAsync(familyId, child, CancellationToken.None);

        Assert.Empty(await BlobsUnder($"{familyId:D}/{child:D}/"));
    }

    [Fact]
    public async Task RemoveFamilyAsync_RemovesEveryChildOfThatFamilyAndNoOtherFamily()
    {
        var familyId = Guid.NewGuid();
        var otherFamily = Guid.NewGuid();
        await WorkspaceSeed.PutAsync(container, familyId, Guid.NewGuid());
        await WorkspaceSeed.PutAsync(container, familyId, Guid.NewGuid());
        await WorkspaceSeed.PutAsync(container, otherFamily, Guid.NewGuid());

        await Store.RemoveFamilyAsync(familyId, CancellationToken.None);

        Assert.Empty(await BlobsUnder($"{familyId:D}/"));
        Assert.Single(await BlobsUnder($"{otherFamily:D}/"));
    }

    private Task<List<string>> BlobsUnder(string prefix) =>
        container
            .GetBlobsAsync(BlobTraits.None, BlobStates.None, prefix, CancellationToken.None)
            .Select(blob => blob.Name)
            .ToListAsync()
            .AsTask();
}
