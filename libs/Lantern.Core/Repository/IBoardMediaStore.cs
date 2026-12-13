using Lantern.Core.Models;

namespace Lantern.Core.Repository;

public interface IBoardMediaStore
{
    Task<MediaFile> ReadAsync(ConceptMediaRef media, CancellationToken cancellationToken);
}
