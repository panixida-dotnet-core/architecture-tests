using PANiXiDA.Core.ArchitectureTests.TestConventions.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.TestConventions.UnitTests.Discovery;

public sealed class IntegrationMethodsTests
{
    [Fact(DisplayName = "Integration method discovery retains the supported public test signatures")]
    public void Read_WithMixedSignatures_SelectsSupportedTestMethods()
    {
        const string source = """
            [Fact] public void Send_Should_Post() { }
            [TheoryAttribute(DisplayName = "case")]
            [InlineData(1)] public async Task<int> Send_Should_Return(int id) { }
            [FactAttribute] public ValueTask Read_Should_Yield() { }
            [Fact] private void Hidden() { }
            [Xunit.Fact] public void Qualified() { }
            public void MissingAttribute() { }
            """;

        IntegrationMethods.Read(source).ShouldBe(["Send_Should_Post", "Send_Should_Return", "Read_Should_Yield"]);
    }
}
