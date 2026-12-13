namespace Lantern.Repository.Documents;

internal sealed class ChapterDocument
{
    public RefinedChapterFile Refined { get; set; }

    public sealed class RefinedChapterFile
    {
        public List<RefinedConceptFile> Concepts { get; set; } = [];
    }

    public sealed class RefinedConceptFile
    {
        public string Id { get; set; }

        public string Name { get; set; }

        public string Summary { get; set; }

        public List<QaFile> Qa { get; set; } = [];
    }

    public sealed class QaFile
    {
        public string Q { get; set; }

        public string A { get; set; }

        public string Try { get; set; }
    }
}
