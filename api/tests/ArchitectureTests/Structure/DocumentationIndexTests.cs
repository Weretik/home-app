using System.Text.RegularExpressions;

namespace ArchitectureTests.Structure;

/// <summary>
/// The records that explain the code stay findable: every ADR follows the ADR template, has its own number and is in
/// the ADR index, every feature specification (SDD) is in its specs index, and every module has its module page. All
/// documentation lives in the repository's root <c>docs/</c> folder, one level above the backend.
/// </summary>
public sealed partial class DocumentationIndexTests
{
    private static string Docs(string path) => Path.GetFullPath(Path.Combine(Repository.Root, "..", "docs", path));

    private static readonly string[] DecisionSections =
    [
        "| **Status** |", "| **Date** |", "| **Decided by** |", "| **Area** |", "| **Related** |",
        "## Context", "## Decision drivers", "## Options considered", "## Decision", "## Consequences",
        "## How it is checked", "## Revisit when", "## History",
    ];

    public static TheoryData<string> SpecFolders => new("specs/backend", "specs/web");

    [Fact]
    public void Every_Decision_FollowsTheTemplate_AndIsInTheIndex()
    {
        var index = File.ReadAllText(Docs("adr/README.md"));

        var violations =
            from file in Directory.EnumerateFiles(Docs("adr"), "*.md")
            let name = Path.GetFileName(file)
            where DecisionFile().IsMatch(name)
            let text = File.ReadAllText(file)
            let missing = DecisionSections.Where(section => !text.Contains(section, StringComparison.Ordinal)).ToList()
            where !index.Contains($"({name})", StringComparison.Ordinal)
                || !text.StartsWith($"# ADR-{name[..4]}: ", StringComparison.Ordinal)
                || missing.Count > 0
            select $"{name}: {string.Join(", ", missing)}";

        Assert.Empty(violations);
    }

    [Fact]
    public void Decision_Numbers_AreUnique()
    {
        var duplicates = Directory.EnumerateFiles(Docs("adr"), "*.md")
            .Select(Path.GetFileName)
            .Where(name => DecisionFile().IsMatch(name!))
            .GroupBy(name => name![..4])
            .Where(group => group.Count() > 1)
            .Select(group => group.Key);

        Assert.Empty(duplicates);
    }

    [Theory]
    [MemberData(nameof(SpecFolders))]
    public void Every_Specification_IsInTheIndex(string folder)
    {
        var specs = Docs(folder);
        if (!Directory.Exists(specs))
            return;
        var index = File.ReadAllText(Path.Combine(specs, "README.md"));

        var violations =
            from module in Directory.EnumerateDirectories(specs)
            from feature in Directory.EnumerateDirectories(module)
            let link = $"{Path.GetFileName(module)}/{Path.GetFileName(feature)}/README.md"
            where !File.Exists(Path.Combine(feature, "README.md")) || !index.Contains($"({link})", StringComparison.Ordinal)
            select link;

        Assert.Empty(violations);
    }

    [Fact]
    public void Every_Module_HasItsModulePage()
    {
        var missing = Repository.Modules
            .Where(module => !File.Exists(Docs($"modules/{module.ToLowerInvariant()}.md")));

        Assert.Empty(missing);
    }

    [GeneratedRegex(@"^\d{4}-.+\.md$")]
    private static partial Regex DecisionFile();
}
