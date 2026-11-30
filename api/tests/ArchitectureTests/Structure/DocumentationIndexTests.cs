using System.Text.RegularExpressions;

namespace ArchitectureTests.Structure;

/// <summary>
/// The records that explain the code stay findable: every ADR has a status and is in its decisions index, every
/// feature specification (SDD) is in its specs index, and every module has its module page. All documentation lives
/// in the repository's root <c>docs/</c> folder, one level above the backend.
/// </summary>
public sealed partial class DocumentationIndexTests
{
    private static string Docs(string path) => Path.GetFullPath(Path.Combine(Repository.Root, "..", "docs", path));

    public static TheoryData<string> DecisionFolders => new("decisions/repository", "decisions/backend", "decisions/web");

    public static TheoryData<string> SpecFolders => new("specs/backend", "specs/web");

    [Theory]
    [MemberData(nameof(DecisionFolders))]
    public void Every_Decision_HasAStatus_AndIsInTheIndex(string folder)
    {
        var index = File.ReadAllText(Docs($"{folder}/README.md"));

        var violations =
            from file in Directory.EnumerateFiles(Docs(folder), "*.md")
            let name = Path.GetFileName(file)
            where DecisionFile().IsMatch(name)
            where !index.Contains($"({name})", StringComparison.Ordinal) || !File.ReadAllText(file).Contains("Status:", StringComparison.Ordinal)
            select name;

        Assert.Empty(violations);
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
