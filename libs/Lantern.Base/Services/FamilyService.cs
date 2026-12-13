using Lantern.Base.Logging;
using Lantern.Core.Actions;
using Lantern.Core.Constants;
using Lantern.Core.Exceptions;
using Lantern.Core.Identity;
using Lantern.Core.Models;
using Lantern.Core.Repository;
using Lantern.Core.Service;
using Microsoft.Extensions.Logging;

namespace Lantern.Base.Services;

internal sealed class FamilyService(
    IFamilyRepository families,
    IChildRepository children,
    IActionPublisher actions,
    IContentRepository content,
    IOneTimeCodeService codes,
    IIdentityResolver identityResolver,
    IValidator<Registration> validator,
    TimeProvider clock,
    ILogger<FamilyService> logger
) : ServiceBase<Family, IFamilyRepository>(families, identityResolver, families), IFamilyService
{
    private const string EraseOperation = "delete-family";

    public async Task<Family> RegisterAsync(Registration registration, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(registration);

        validator.Validate(registration);

        var identity = Identity;
        // Before any write, so a repeat register leaves nothing behind; the repository still settles a real race.
        if (await Families.FindParentAsync(identity.Uid, cancellationToken) is not null)
        {
            throw new LanternException(LanternErrorCode.AlreadyRegistered);
        }

        // The phone picks the Family id (the first Child is locked with a key tied to it), so refuse one in use.
        if (await Families.SingleOrNullAsync(registration.FamilyId, registration.FamilyId, cancellationToken) is not null)
        {
            throw new LanternException(LanternErrorCode.FamilyIdTaken);
        }

        var now = clock.GetUtcNow();
        var family = new Family
        {
            FamilyId = registration.FamilyId,
            Region = registration.Region.Trim(),
            Board = registration.Board,
            RecoveryWrappedKey = registration.RecoveryWrappedKey,
            RecoverySalt = registration.RecoverySalt,
            CreatedAt = now,
        };
        var parent = new Parent
        {
            ParentId = Guid.NewGuid(),
            FamilyId = family.FamilyId,
            Name = registration.ParentName,
            Email = registration.ParentEmail,
            Language = registration.Language,
            ConsentVersion = registration.ConsentNoticeVersion.Trim(),
            ConsentAt = now,
            CreatedAt = now,
        };
        Child[] added =
        [
            .. registration.Children.Select(
                (child, position) =>
                    new Child
                    {
                        FamilyId = family.FamilyId,
                        ChildId = Guid.NewGuid(),
                        Name = child.Name,
                        School = child.School,
                        ClassLevel = child.ClassLevel,
                        BirthYear = child.BirthYear,
                        Position = position,
                        CreatedAt = now,
                        Status = ChildStatus.Active,
                    }
            ),
        ];

        await Families.RegisterAsync(identity.Uid, family, parent, added, cancellationToken);

        BaseLog.FamilyRegistered(logger, family.FamilyId, added.Length);

        family.Parent = parent;
        family.Children = added;

        return family;
    }

    public async Task<Family> MeAsync(CancellationToken cancellationToken)
    {
        var parent =
            await Families.FindParentAsync(Identity.Uid, cancellationToken) ?? throw new LanternException(LanternErrorCode.NotRegistered);
        var family =
            await Families.SingleOrNullAsync(parent.FamilyId, parent.FamilyId, cancellationToken)
            ?? throw new InvalidOperationException("A parent's profile points at a family that has no family row.");

        family.Parent = parent;
        family.Children =
        [
            .. (await children.CollectionAsync(parent.FamilyId, cancellationToken)).Where(child =>
                child.Status == ChildStatus.Active
            ),
        ];

        return family;
    }

    // The ledger row is the commit point; removing the profiles locks every Parent out without a status check on
    // each request.
    public async Task EraseAsync(string proof, CancellationToken cancellationToken)
    {
        codes.RequireProof(proof, EraseOperation, string.Empty);

        var familyId = await FamilyIdAsync(cancellationToken);
        var payload = new RemoveFamilyPayload(familyId);
        var message = await actions.RecordAsync(ActionType.RemoveFamily, familyId.ToString("N"), payload, cancellationToken);
        await Families.RemoveParentsAsync(familyId, cancellationToken);
        content.ForgetFamily(familyId);
        await actions.SendAsync(message, cancellationToken);
        BaseLog.FamilyDeleteRequested(logger, familyId);
    }
}
