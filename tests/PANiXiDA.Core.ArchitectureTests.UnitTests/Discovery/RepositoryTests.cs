using PANiXiDA.Core.ArchitectureTests.Discovery;
using PANiXiDA.Core.ArchitectureTests.Validation;

namespace PANiXiDA.Core.ArchitectureTests.UnitTests.Discovery;

public sealed class RepositoryTests
{
    [Fact(DisplayName = "The source path is relative to the test project and explicit missing roots fail")]
    public void FindSource_WithNestedTestProject_IsIndependentOfWorkingDirectory()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var tests = root.CreateSubdirectory("tests/Nested").FullName;
            Should.Throw<DirectoryNotFoundException>(() => Repository.FindSource(tests, ""));
            var source = root.CreateSubdirectory("src").FullName;
            Repository.FindSource(tests, "").ShouldBe(source);
            Repository.FindSource(tests, "../..").ShouldBe(source);
            Should.Throw<DirectoryNotFoundException>(() => ArchitectureSuite.Discover(tests, tests, "missing"));
            Should.Throw<InvalidOperationException>(() => ArchitectureSuite.Discover(tests, tests));
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact(DisplayName = "Invalid discovery inputs fail before reading the repository")]
    public void Discover_WithInvalidArguments_Throws()
    {
        Should.Throw<ArgumentException>(() => ArchitectureSuite.Discover(" ", "."));
        Should.Throw<ArgumentException>(() => ArchitectureSuite.Discover(".", ""));
        Should.Throw<ArgumentNullException>(() => ArchitectureSuite.Discover(".", ".", null!));
        Should.Throw<ArgumentNullException>(() => ArchitectureSuite.Discover(".", ".", profile: null!));
        Should.Throw<ArgumentNullException>(() => ArchitectureSuite.Discover(".", ".", "", "", null!));
    }
}
