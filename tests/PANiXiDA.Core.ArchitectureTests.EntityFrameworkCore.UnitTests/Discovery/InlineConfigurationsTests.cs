using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.UnitTests.Discovery;

public sealed class InlineConfigurationsTests
{
    [Fact(DisplayName = "Only physical declarations of the write context can contribute inline mappings")]
    public void Find_WithPartialContextAndBuildOutputs_CollectsEntityArguments()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var space = typeof(ExampleWriteDbContext).Namespace;
            File.WriteAllText(Path.Combine(directory.FullName, "Map.cs"), $$"""
                namespace {{space}};
                partial class ExampleWriteDbContext
                {
                    void Configure()
                    {
                        model.Entity<Models.Order>();
                        model.Entity<Product>();
                        model.Entity<One, Two>();
                        model.Ignore<User>();
                    }
                    class Nested { void Map() => model.Entity<NestedOnly>(); }
                }
                class OtherContext { void Map() => model.Entity<ReadOnly>(); }
                """);
            const string ignored = "class ExampleWriteDbContext { void Configure() => model.Entity<Ignored>(); }";
            File.WriteAllText(Path.Combine(directory.FullName, "Other.cs"), "namespace Foreign; " + ignored);
            File.WriteAllText(Path.Combine(directory.FullName, "Helper.cs"), $"namespace {space}; class Helper {{ }}");
            foreach (var output in new[] { "bin", "OBJ" })
            {
                File.WriteAllText(Path.Combine(directory.CreateSubdirectory(output).FullName, "Output.cs"), $"namespace {space}; " + ignored);
            }

            var names = InlineConfigurations.Find(directory.FullName, [typeof(ExampleWriteDbContext)]);

            names.Order().ShouldBe(["Order", "Product"]);
        }
        finally
        {
            directory.Delete(true);
        }
    }

    private sealed class ExampleWriteDbContext;
}
