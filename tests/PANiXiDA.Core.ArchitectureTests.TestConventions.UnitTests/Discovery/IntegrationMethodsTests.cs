using PANiXiDA.Core.ArchitectureTests.TestConventions.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.TestConventions.UnitTests.Discovery;

public sealed class IntegrationMethodsTests
{
    [Fact(DisplayName = "Integration method discovery retains the supported public test signatures")]
    public void Read_WithMixedSignatures_SelectsSupportedTestMethods()
    {
        const string source = """
            class Tests
            {
                [Fact] public void Send_Should_Post() { }
                [TheoryAttribute(DisplayName = "case")]
                [InlineData(1)] public async Task<int> Send_Should_Return(int id) { }
                [FactAttribute] public ValueTask Read_Should_Yield() { }
                [Fact] private void Hidden() { }
                [Xunit.Fact] public void Qualified() { }
                public void MissingAttribute() { }
                [Fake] public void Fake() { }
                [Fact] public int Unsupported() => 0;
                [Fact] public CustomTask Custom() => throw new Exception();
                [Fact] public System.Threading.Tasks.Task QualifiedReturn() => throw new Exception();
                [Fact] public Task Async() => throw new Exception();
                [Theory] public ValueTask<int> Value() => throw new Exception();
                // [Fact] public void Commented() { }
                const string Example = "[Fact] public void InString() { }";
            }
            """;

        IntegrationMethods.Read(source).ShouldBe(["Send_Should_Post", "Send_Should_Return", "Read_Should_Yield", "Async", "Value"]);
    }
}
