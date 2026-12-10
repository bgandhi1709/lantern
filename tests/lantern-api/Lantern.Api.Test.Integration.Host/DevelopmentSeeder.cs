using Azure.Storage.Blobs;
using Lantern.Core.Configuration;
using Lantern.Core.Constants;
using Lantern.Core.Models;
using Lantern.Core.Repository;
using Lantern.Core.Security;
using Lantern.Core.Storage;
using Lantern.Repository.Entities;
using Lantern.Repository.UnitOfWork;
using Microsoft.Extensions.Configuration;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Options;

namespace Lantern.Api.Test.Integration.Host;

internal sealed class DevelopmentSeeder(
    IFamilyRepository families,
    ICryptoService crypto,
    IUnitOfWork<ParentEntity> parents,
    IOptions<CatalogOptions> catalog,
    BlobServiceClient blobs,
    CosmosClient cosmos,
    IOptions<CosmosOptions> cosmosOptions,
    ContentLayout layout,
    IConfiguration configuration,
    TimeProvider clock
)
{
    internal const string ParentOneUid = "dev-parent-1";
    internal const string ParentTwoUid = "dev-parent-2";
    private const int ClassCount = 10;

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        // deploy/local/load-uat-masters.sh puts the real masters in Azurite and turns this off, so they are not overwritten.
        if (configuration.GetValue("Local:SeedBoardMasters", true))
        {
            await LocalBoardMasters.SeedAsync(blobs, catalog.Value, cancellationToken);
        }

        await LocalBoardContent.LoadAsync(blobs, catalog.Value, cosmos, cosmosOptions.Value, layout, cancellationToken);

        var first = await families.FindParentAsync(ParentOneUid, cancellationToken) ?? await RegisterFirstAsync(cancellationToken);

        if (await families.FindParentAsync(ParentTwoUid, cancellationToken) is null)
        {
            await AddSecondParentAsync(first.FamilyId, cancellationToken);
        }
    }

    private async Task<Parent> RegisterFirstAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var family = new Family
        {
            FamilyId = Guid.NewGuid(),
            Region = "Gujarat",
            Board = BoardType.Cbse,
            RecoveryWrappedKey = "dev-recovery-wrapped-key",
            RecoverySalt = "dev-recovery-salt",
            CreatedAt = now,
        };
        var parent = new Parent
        {
            ParentId = Guid.NewGuid(),
            FamilyId = family.FamilyId,
            Name = "locked:Dev Parent One",
            Email = "locked:dev-parent-1@lantern.local",
            Language = "en",
            ConsentVersion = "dev",
            ConsentAt = now,
            CreatedAt = now,
        };
        List<Child> children =
        [
            .. Enumerable
                .Range(1, ClassCount)
                .Select(level => new Child
                {
                    FamilyId = family.FamilyId,
                    ChildId = Guid.NewGuid(),
                    Name = $"locked:Dev Child {level}",
                    School = "locked:Lantern Dev School",
                    ClassLevel = level,
                    BirthYear = $"locked:{now.Year - (level + 5)}",
                    Position = level - 1,
                    CreatedAt = now,
                    Status = ChildStatus.Active,
                }),
        ];

        await families.RegisterAsync(ParentOneUid, family, parent, children, cancellationToken);

        return parent;
    }

    private async Task AddSecondParentAsync(Guid familyId, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        await parents.AddAsync(
            new ParentEntity
            {
                ParentId = Guid.NewGuid(),
                FamilyId = familyId,
                UidHash = crypto.Hash(ParentTwoUid),
                Name = "locked:Dev Parent Two",
                Email = "locked:dev-parent-2@lantern.local",
                Language = "gu",
                ConsentVersion = "dev",
                ConsentAt = now,
                CreatedAt = now,
            },
            cancellationToken
        );
    }
}
