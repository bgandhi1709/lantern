using Lantern.Base.Services;

namespace Lantern.Base.Interactors;

internal sealed class EraseFamilyInteractor(IFamilyService families, ISubjectService subjects) : IEraseFamilyInteractor
{
    public async Task EraseAsync(string proof, CancellationToken cancellationToken)
    {
        var familyId = await families.EraseAsync(proof, cancellationToken);
        subjects.ForgetFamily(familyId);
    }
}
