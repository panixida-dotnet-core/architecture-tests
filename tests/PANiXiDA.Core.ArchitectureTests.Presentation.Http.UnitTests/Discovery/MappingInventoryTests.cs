using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;
using PANiXiDA.Core.ArchitectureTests.Presentation.Http.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.Presentation.Http.UnitTests.Discovery;

public sealed class MappingInventoryTests
{
    [Fact(DisplayName = "Only compiled sources from selected production projects participate")]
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
        Add("Shop.Host", source, "Host.cs");

        string[] projects = ["A.Presentation", "B.Presentation", "App.Application"];
        var paths = projects.Select(name => Path.Combine(source, name + ".csproj"));
        var files = MappingInventory.Documents(solution, paths).ToArray();

        var unnamed = solution.Projects.SelectMany(project => project.Documents).Single(document => document.FilePath is null);
        MappingInventory.IsMappingDocument(unnamed, source).ShouldBeFalse();
        files.Select(file => file.Name).ShouldBe(["B.cs", "Data.cs", "A.cs", "BIN/Test.cs", "Generated/Test.cs",
            "Z.cs", "mIGRations/Test.cs", "obj/Test.cs", "../src2/Linked.cs"], ignoreOrder: true);
        files.Where(file => MappingInventory.IsMappingDocument(file, source)).Select(file => file.Name)
            .ShouldBe(["B.cs", "A.cs", "Z.cs"]);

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

    [Fact(DisplayName = "Compiled endpoints outside the inspected documents require no mappings")]
    public void Bind_WithExcludedEndpoint_Passes()
    {
        var module = new PresentationModule("Sales.Presentation", [], []) { Endpoints = [typeof(MappingInventoryTests)] };

        MappingInventory.Bind([], [module], [], ["IInherited"]).ShouldBeEmpty();
    }

    [Fact(DisplayName = "A compiled endpoint without a mapping is reported by name")]
    public void Bind_WithUnmappedEndpoint_Throws()
    {
        var module = new PresentationModule("Sales.Presentation", [], []) { Endpoints = [typeof(MappingInventoryTests)] };

        Should.Throw<InvalidOperationException>(() => MappingInventory.Bind([], [module], [], [typeof(MappingInventoryTests).FullName!]))
            .Message.ShouldContain(typeof(MappingInventoryTests).FullName!);
    }

    [Fact(DisplayName = "A source mapping without a compiled endpoint fails discovery")]
    public void Bind_WithMissingEndpoint_Throws()
    {
        var source = new MappingSource("Missing", 0, ["GET"], null);

        Should.Throw<KeyNotFoundException>(() => MappingInventory.Bind([source], [], [], [])).Message.ShouldContain("Missing");
    }
}
