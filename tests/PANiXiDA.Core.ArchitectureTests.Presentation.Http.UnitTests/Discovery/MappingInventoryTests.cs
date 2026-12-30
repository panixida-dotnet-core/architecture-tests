using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;
using PANiXiDA.Core.ArchitectureTests.Presentation.Http.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.Presentation.Http.UnitTests.Discovery;

public sealed class MappingInventoryTests
{
    [Fact(DisplayName = "Only solution documents in production Presentation projects under src participate")]
    public void Documents_WithLinkedAndExcludedPaths_ReturnsOrderedSources()
    {
        using var workspace = new AdhocWorkspace();
        var source = Path.Combine(Path.GetTempPath(), "src");
        var solution = workspace.CurrentSolution;
        Add("B.Presentation", source, "Z.cs", "A.cs", "obj/Test.cs", "BIN/Test.cs", "Generated/Test.cs", "mIGRations/Test.cs",
            "../src2/Linked.cs", null);
        Add("A.Presentation", source, "B.cs");
        Add("Outside.Presentation", source + "2", "../src/Sample.cs");
        Add("App.Application", source, "Data.cs");
        Add("Lower.presentation", source, "Other.cs");

        var files = MappingInventory.Documents(solution, source).Select(file => file.Name);

        files.ShouldBe(["B.cs", "A.cs", "Z.cs"]);

        void Add(string assembly, string folder, params string?[] paths)
        {
            var project = ProjectId.CreateNewId();
            solution = solution.AddProject(ProjectInfo.Create(project, VersionStamp.Create(), assembly, assembly, LanguageNames.CSharp,
                filePath: Path.Combine(folder, assembly + ".csproj")));
            foreach (var path in paths)
            {
                solution = solution.AddDocument(DocumentId.CreateNewId(project), path ?? "Unnamed", SourceText.From(string.Empty),
                    filePath: path is null ? null : Path.GetFullPath(path, folder));
            }
        }
    }

    [Fact(DisplayName = "A source mapping without a compiled endpoint fails discovery")]
    public void Bind_WithMissingEndpoint_Throws()
    {
        var source = new MappingSource("Missing", 0, ["GET"], null);

        Should.Throw<KeyNotFoundException>(() => MappingInventory.Bind([source], [], [])).Message.ShouldContain("Missing");
    }
}
