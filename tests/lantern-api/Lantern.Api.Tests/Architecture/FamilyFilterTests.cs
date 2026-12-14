namespace Lantern.Api.Tests.Architecture;

public sealed class FamilyFilterTests
{
    private static readonly string[] OutsideAnyFamily = ["ActionLedger.cs"];

    private const string LookupBeforeTheFamilyIsKnown = "profile.UidHash == uidHash";

    private const string PlansEveryFamilyShares = "plans.EmptyQueryable";

    [Fact]
    public void EveryQueryOnFamilyData_GoesThroughTheFamilyFilter()
    {
        var repository = new DirectoryInfo(Path.Combine(LanternAssemblies.RepositoryRoot.FullName, "libs", "Lantern.Repository"));
        var unfiltered = repository
            .EnumerateFiles("*.cs", SearchOption.AllDirectories)
            .Where(file => !file.FullName.Contains($"{Path.DirectorySeparatorChar}UnitOfWork{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(file => !OutsideAnyFamily.Contains(file.Name))
            .SelectMany(file => File.ReadLines(file.FullName).Select(line => (file.Name, Line: line.Trim())))
            .Where(entry => entry.Line.Contains("EmptyQueryable", StringComparison.Ordinal) || entry.Line.Contains(".Locked(", StringComparison.Ordinal))
            .Where(entry => !entry.Line.Contains("Implicit(", StringComparison.Ordinal) && !entry.Line.Contains(LookupBeforeTheFamilyIsKnown, StringComparison.Ordinal))
            .Where(entry => !entry.Line.Contains(PlansEveryFamilyShares, StringComparison.Ordinal))
            .Select(entry => $"{entry.Name}: {entry.Line}")
            .ToList();

        Assert.Empty(unfiltered);
    }
}
