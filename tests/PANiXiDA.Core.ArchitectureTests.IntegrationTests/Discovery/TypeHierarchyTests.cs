using PANiXiDA.Core.ArchitectureTests.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.IntegrationTests.Discovery;

public sealed class TypeHierarchyTests
{
    private const string MissingAssembly = "NotBuilt.Contracts";

    [Fact(DisplayName = "The hierarchy rejects missing and incorrectly named assemblies")]
    public void Load_WithInvalidAssembly_ReportsItsName()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            using (var empty = new TypeHierarchy(directory.FullName))
            {
                Should.Throw<FileNotFoundException>(() => empty.Load(MissingAssembly))
                    .Message.ShouldContain(MissingAssembly);
            }

            File.Copy(typeof(TypeHierarchy).Assembly.Location, Path.Combine(directory.FullName, MissingAssembly + ".dll"));
            using var hierarchy = new TypeHierarchy(directory.FullName);
            Should.Throw<InvalidOperationException>(() => hierarchy.Load(MissingAssembly))
                .Message.ShouldContain(MissingAssembly);
        }
        finally
        {
            directory.Delete(true);
        }
    }
}
