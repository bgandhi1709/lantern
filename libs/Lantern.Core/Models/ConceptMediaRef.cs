using Lantern.Core.Constants;

namespace Lantern.Core.Models;

public sealed class ConceptMediaRef(BoardType board, string bookId, string chapterId, string conceptId, ConceptMedia media)
{
    public BoardType Board { get; } = board;

    public string BookId { get; } = bookId;

    public string ChapterId { get; } = chapterId;

    public string ConceptId { get; } = conceptId;

    public ConceptMedia Media { get; } = media;
}
