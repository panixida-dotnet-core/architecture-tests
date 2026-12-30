using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using PANiXiDA.Core.ArchitectureTests.Presentation.Http.Validation;

namespace PANiXiDA.Core.ArchitectureTests.Presentation.Http.UnitTests.Validation;

public sealed class HttpPipelineTests
{
    [Theory(DisplayName = "Only invocations bound to the Core HTTP registration methods are violations outside Host")]
    [InlineData("PANiXiDA.Core.Presentation.Http", true)]
    [InlineData("Unrelated", false)]
    public void Violations_Should_ReportCoreCalls_When_UnrelatedMethodsShareTheirName(string assembly, bool core)
    {
        var tree = CSharpSyntaxTree.ParseText("""
            using PANiXiDA.Core.Presentation.Http.DependencyInjection;
            namespace PANiXiDA.Core.Presentation.Http.DependencyInjection
            {
                public static class ServiceCollectionExtensions
                {
                    public static void AddHttp(this object services) { }
                    public static void UseHttp(object app) { }
                }
            }
            class Module
            {
                void UseHttp() { }
                void Configure()
                {
                    UseHttp();
                    this.AddHttp();
                    ServiceCollectionExtensions.UseHttp(this);
                }
            }
            """, cancellationToken: TestContext.Current.CancellationToken);
        var compilation = CSharpCompilation.Create(assembly, [tree], [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)]);

        var violations = HttpPipeline.Violations(compilation.GetSemanticModel(tree), "Module.cs");

        violations.ShouldBe(core ? ["Module.cs:16: AddHttp must be called from Host.", "Module.cs:17: UseHttp must be called from Host."] : Array.Empty<string>());
    }
}
