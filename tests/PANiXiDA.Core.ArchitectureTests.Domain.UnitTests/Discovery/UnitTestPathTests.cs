using PANiXiDA.Core.ArchitectureTests.Domain.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.Domain.UnitTests.Discovery;

public sealed class UnitTestPathTests
{
    [Fact(DisplayName = "Generic arity is removed and the namespace becomes nested directories")]
    public void For_WithGenericType_MirrorsTheNamespace()
    {
        var path = UnitTestPath.For(typeof(Sample<>));

        path.ShouldBe(Path.Combine("tests", "Modules", "Domain", "PANiXiDA.Core.ArchitectureTests.Domain.UnitTests",
            "Domain", "Discovery", "SampleTests.cs"));
    }

    [Fact(DisplayName = "The assembly namespace maps to the root of the Domain folder")]
    public void RelativeNamespace_WithRootNamespace_ReturnsEmpty()
    {
        var type = typeof(UnitTestPathTests);

        UnitTestPath.RelativeNamespace(type, type.Namespace!).ShouldBeEmpty();
    }

    [Fact(DisplayName = "Domain namespaces cannot match only part of a segment")]
    public void RelativeNamespace_WithUnrelatedNamespace_Throws()
    {
        Should.Throw<InvalidOperationException>(() => UnitTestPath.RelativeNamespace(typeof(string), "Sys"));
    }

    [Fact(DisplayName = "A domain type must have a namespace")]
    public void RelativeNamespace_WithoutNamespace_Throws()
    {
        var global = new { Value = 1 };

        Should.Throw<InvalidOperationException>(() => UnitTestPath.RelativeNamespace(global.GetType(), "Sample"))
            .Message.ShouldContain("does not have a namespace");
    }

    private sealed class Sample<T>;
}
