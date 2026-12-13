using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Lantern.Api.Tests.Infrastructure;
using Lantern.Core.Constants;
using Lantern.Repository.Entities;

namespace Lantern.Functions.Tests.Infrastructure;

internal sealed class StorageProbe(AzuriteFixture azurite, SqlFixture sql)
{
    private readonly SqlProbe rows = new(sql.ConnectionString);

    public BlobContainerClient Blobs => azurite.CreateBlobClient().GetBlobContainerClient(TestSettings.WorkspaceContainer);

    public async Task<List<string>> BlobNamesAsync(string prefix)
    {
        var names = new List<string>();
        try
        {
            await foreach (var blob in Blobs.GetBlobsAsync(BlobTraits.None, BlobStates.None, prefix, CancellationToken.None))
            {
                names.Add(blob.Name);
            }
        }
        catch (Azure.RequestFailedException ex) when (ex.ErrorCode == BlobErrorCode.ContainerNotFound)
        {
        }

        return names;
    }

    public async Task<List<ActionEntity>> PendingLedgerAsync(ActionType type, string id) => await PendingAsync(await LedgerAsync(type, id));

    public async Task<string> DoneByAsync(ActionType type, string id)
    {
        var actionType = type.ToString();
        var done = await rows.RowsAsync<ActionDoneEntity>(row => row.ActionType == actionType && row.ActionId == id);

        return string.Join(',', done.Select(row => row.Subscriber).Order());
    }

    public async Task<List<ActionEntity>> RemoveWorkspaceLedgerAsync(Guid familyId)
    {
        var prefix = $"{familyId:N}_";

        return await rows.RowsAsync<ActionEntity>(row => row.ActionType == nameof(ActionType.RemoveWorkspace) && row.ActionId.StartsWith(prefix));
    }

    public async Task<List<ActionEntity>> PendingRemoveWorkspaceLedgerAsync(Guid familyId) => await PendingAsync(await RemoveWorkspaceLedgerAsync(familyId));

    public async Task<List<object>> FamilyRowsAsync(Guid familyId) =>
        [
            .. await rows.RowsAsync<FamilyEntity>(row => row.FamilyId == familyId),
            .. await rows.RowsAsync<ChildEntity>(row => row.FamilyId == familyId),
            .. await rows.RowsAsync<ChapterAttemptEntity>(row => row.FamilyId == familyId),
        ];

    public async Task<List<ParentEntity>> ProfilesAsync(Guid familyId) => await rows.RowsAsync<ParentEntity>(row => row.FamilyId == familyId);

    public async Task<ChildEntity> ChildRowAsync(Guid familyId, Guid childId) =>
        (await rows.RowsAsync<ChildEntity>(row => row.FamilyId == familyId && row.ChildId == childId)).SingleOrDefault();

    public Task DeleteChildRowAsync(Guid familyId, Guid childId) =>
        rows.ExecuteAsync($"DELETE FROM child WHERE family_id = {familyId} AND child_id = {childId}");

    private async Task<List<ActionEntity>> LedgerAsync(ActionType type, string id)
    {
        var actionType = type.ToString();

        return await rows.RowsAsync<ActionEntity>(row => row.ActionType == actionType && row.ActionId == id);
    }

    private async Task<List<ActionEntity>> PendingAsync(List<ActionEntity> ledger)
    {
        var pending = new List<ActionEntity>();
        foreach (var row in ledger)
        {
            if ((await DoneByAsync(Enum.Parse<ActionType>(row.ActionType), row.ActionId)).Length == 0)
            {
                pending.Add(row);
            }
        }

        return pending;
    }
}
