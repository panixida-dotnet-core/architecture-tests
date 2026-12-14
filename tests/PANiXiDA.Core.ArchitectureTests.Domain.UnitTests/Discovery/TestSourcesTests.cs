using PANiXiDA.Core.ArchitectureTests.Domain.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.Domain.UnitTests.Discovery;

public sealed class TestSourcesTests
{
    [Fact(DisplayName = "Source discovery counts each attributed method once and uses the syntax identifier")]
    public void MethodNames_WithMixedAttributes_ReturnsOnlyTestDeclarations()
    {
        const string source = """
            class Sample
            {
                [Fact] void @Create_Should_Work() { }
                [Xunit.TheoryAttribute, InlineData(1)] void Load(int value) { }
                [Alias::FactAttribute] void Save() { }
                [Other, global::Xunit.Theory, Fact] void Delete() { }
                [Fact<int>] void Generic() { }
                [NotFact] void Helper() { }
                void Ordinary() { }
                // [Fact] void InComment() { }
            }
            """;

        var names = TestSources.MethodNames(source);

        names.ShouldBe(["Create_Should_Work", "Load", "Save", "Delete"]);
    }

    [Theory(DisplayName = "Only bin and obj directories inside the test tree exclude source files")]
    [InlineData("repositories")]
    [InlineData("bin")]
    [InlineData("OBJ")]
    public void Files_WithBuildOutputs_IgnoresCheckoutAncestors(string parent)
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var repository = root.CreateSubdirectory(Path.Combine(parent, "shop"));
            var tests = repository.CreateSubdirectory("tests");
            foreach (var folder in new[] { "BiN", "OBJ", "Objects" })
            {
                File.WriteAllText(Path.Combine(tests.CreateSubdirectory(folder).FullName, "Sample.cs"), "");
            }

            File.WriteAllText(Path.Combine(tests.FullName, "Notes.cs.txt"), "");

            var paths = TestSources.Files(repository.FullName);

            paths.Single().ShouldBe(Path.Combine(tests.FullName, "Objects", "Sample.cs"));
        }
        finally
        {
            root.Delete(true);
        }
    }
}
