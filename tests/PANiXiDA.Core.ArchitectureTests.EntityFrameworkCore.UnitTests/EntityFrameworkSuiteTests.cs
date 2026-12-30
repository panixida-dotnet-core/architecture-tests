using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.UnitTests;

public sealed class EntityFrameworkSuiteTests
{
    [Fact(DisplayName = "Discovery validates all inputs before scanning the repository")]
    public void Discover_WithInvalidArguments_Throws()
    {
        var options = new EntityFrameworkOptions();

        Should.Throw<ArgumentException>(() => EntityFrameworkSuite.Discover(" ", options));
        Should.Throw<ArgumentNullException>(() => EntityFrameworkSuite.Discover(".", null!));
        Should.Throw<ArgumentNullException>(() => EntityFrameworkSuite.Discover(".", options, null!));
        Should.Throw<ArgumentNullException>(() => EntityFrameworkSuite.Discover(".", options, "", null!));
    }

    [Fact(DisplayName = "Default sorting enforcement is opt-in and requires no DI setup")]
    public void ValidateDefaultSorting_WithNoSortings_Passes()
    {
        var options = new EntityFrameworkOptions();
        options.RequireDefaultSorting.ShouldBeFalse();
        options.RequireDefaultSorting = true;
        var assembly = typeof(EntityFrameworkSuiteTests).Assembly;
        var module = new PersistenceModule("Store.Sales", assembly, assembly, typeof(EntityFrameworkSuite).Assembly);
        var suite = new EntityFrameworkSuite([module], options);

        Should.NotThrow(suite.ValidateDefaultSorting);
    }

    [Fact(DisplayName = "An empty source directory cannot pass either runtime check")]
    public void Discover_WithEmptySource_RejectsMissingModules()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            directory.CreateSubdirectory("src");

            var failure = Should.Throw<InvalidOperationException>(() =>
                EntityFrameworkSuite.Discover(directory.FullName, new EntityFrameworkOptions()));

            failure.Message.ShouldContain("No modules");
        }
        finally
        {
            directory.Delete(true);
        }
    }
}
