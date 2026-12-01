using System.Net;
using System.Net.Http.Json;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace Lantern.Api.Test.Integration.E2E;

// Needs the local Docker stack (deploy/local). Its own class, so its own registered Family: the others keep theirs.
[Trait("Category", "E2E")]
public sealed class FamilyDeleteE2ETests(RegisteredFamilyFixture fixture) : IClassFixture<RegisteredFamilyFixture>
{
    private static readonly Uri Register = new("/v1/register", UriKind.Relative);
    private static readonly Uri Me = new("/v1/me", UriKind.Relative);

    [Fact]
    public async Task DeleteTheFamily_LocksTheCallerOut_AndTheWorkerErasesItsWorkspaces()
    {
        var prefix = $"{fixture.Family.FamilyId:D}/";
        await LocalWorkspace.PlantAsync(fixture.Family.FamilyId, fixture.Family.Children[0].ChildId);

        var refused = await fixture.DeleteFamilyAsync(proof: null);
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await fixture.Client.GetAsync(Me)).StatusCode);

        var deleted = await fixture.DeleteFamilyWithCodeAsync();

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await fixture.Client.GetAsync(Me)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await fixture.Client.PostAsJsonAsync(Register, RegisteredFamilyFixture.ValidBody())).StatusCode);
        Assert.True(await WaitAsync(async () => !await AnyAsync(LocalWorkspace.Container, prefix)), "The worker did not erase the Family in time.");
    }

    private static async Task<bool> AnyAsync(BlobContainerClient container, string prefix) =>
        await container.GetBlobsAsync(BlobTraits.None, BlobStates.None, prefix, CancellationToken.None).AnyAsync();

    private static async Task<bool> WaitAsync(Func<Task<bool>> done)
    {
        var deadline = DateTime.UtcNow.AddSeconds(60);
        while (DateTime.UtcNow < deadline && !await done())
        {
            await Task.Delay(500);
        }

        return await done();
    }
}
