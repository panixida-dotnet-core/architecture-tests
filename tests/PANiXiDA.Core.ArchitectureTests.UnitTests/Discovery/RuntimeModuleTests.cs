using PANiXiDA.Core.ArchitectureTests.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.UnitTests.Discovery;

public sealed class RuntimeModuleTests
{
    [Fact(DisplayName = "Only assignable declared interfaces in the specified layers are contracts")]
    public void Implementations_WithGenericDefinition_RequiresAssignableLocalInterface()
    {
        var assembly = typeof(RuntimeModuleTests).Assembly;

        var pairs = RuntimeModule.Implementations(assembly, assembly).ToArray();

        pairs.ShouldNotContain(pair => pair.Implementation == typeof(GenericOnly));
        pairs.Single(pair => pair.Implementation == typeof(Catalog)).Contracts.ShouldBe([typeof(ICatalog)]);
    }

    private interface IStore<T>;

    private interface ICatalog : IStore<int>;

    private sealed class GenericOnly : IStore<int>;

    private sealed class Catalog : ICatalog;
}
