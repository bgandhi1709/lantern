using Lantern.Core.Constants;
using Lantern.Core.Models;

namespace Lantern.Core.Repository;

public interface IBoardMediaStore
{
    Task<MediaFile> ReadAsync(BoardType board, string bookId, string chapterId, string conceptId, ConceptMedia media, CancellationToken cancellationToken);
}
