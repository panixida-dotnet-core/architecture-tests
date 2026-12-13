using PANiXiDA.Core.ArchitectureTests.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.UnitTests.Discovery;

public sealed class SolutionProjectsTests
{
    [Fact(DisplayName = "Solution discovery prefers the root slnx and rejects ambiguous solutions")]
    public void Find_WithSeveralSolutions_DoesNotCombinePartialProjectLists()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(root.FullName, "Shop.slnx");
            File.WriteAllText(Path.Combine(root.CreateSubdirectory("tests").FullName, "Tests.slnx"), "");
            SolutionProjects.Find(root.FullName).ShouldBeNull();
            File.WriteAllText(Path.Combine(root.FullName, "Legacy.sln"), "");
            File.WriteAllText(path, "<Solution />");
            SolutionProjects.Find(root.FullName).ShouldBe(path);

            File.WriteAllText(Path.Combine(root.FullName, "Other.slnx"), "<Solution />");

            Should.Throw<InvalidOperationException>(() => SolutionProjects.Find(root.FullName)).Message.ShouldContain("Multiple");
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact(DisplayName = "An invalid solution cannot silently disable membership checks")]
    public void Read_WithInvalidSolution_FailsWithPath()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(root.FullName, "Broken.slnx");
            File.WriteAllText(path, "<invalid");

            Should.Throw<InvalidOperationException>(() => SolutionProjects.Read(path)).Message.ShouldContain("Broken.slnx");
        }
        finally
        {
            root.Delete(true);
        }
    }
}
