namespace Lantern.Base.Interactors;

public interface IEraseFamilyInteractor
{
    Task EraseAsync(string proof, CancellationToken cancellationToken);
}
