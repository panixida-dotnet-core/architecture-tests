using PANiXiDA.Core.ArchitectureTests.TestConventions.Validation;

namespace PANiXiDA.Core.ArchitectureTests.TestConventions.UnitTests.Validation;

public sealed class TestGroupTests
{
    [Fact(DisplayName = "Both checks reject empty discovery")]
    public void Validate_WithoutTargets_RejectsMissingTypes()
    {
        var group = new TestGroup("handlers", () => []);

        Should.Throw<InvalidOperationException>(() => group.ValidateFiles(true)).Message.ShouldContain("handlers");
        Should.Throw<InvalidOperationException>(group.ValidateMethods).Message.ShouldContain("handlers");
    }

    [Fact(DisplayName = "Only application unit files require a Fact or Theory for the file check")]
    public void ValidateFiles_WithEmptyFile_AppliesTheSelectedConvention()
    {
        var group = new TestGroup("types", () => [new TestTarget(typeof(string), [], "EmptyTests.cs", [])]);

        group.ValidateFiles(false);
        Should.Throw<InvalidOperationException>(() => group.ValidateFiles(true)).Message.ShouldContain("EmptyTests.cs");
    }
}
