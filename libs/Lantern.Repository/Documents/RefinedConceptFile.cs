namespace Lantern.Repository.Documents;

internal sealed class RefinedConceptFile
{
    public string Id { get; set; }

    public string Name { get; set; }

    public string Summary { get; set; }

    public List<QaFile> Qa { get; set; } = [];
}
