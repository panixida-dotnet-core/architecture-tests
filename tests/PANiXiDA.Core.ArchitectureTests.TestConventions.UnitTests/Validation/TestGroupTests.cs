using PANiXiDA.Core.ArchitectureTests.TestConventions.Validation;

namespace PANiXiDA.Core.ArchitectureTests.TestConventions.UnitTests.Validation;

public sealed class TestGroupTests
{
    [Fact(DisplayName = "Test files and methods are optional without production targets")]
    public void Validate_WithoutTargets_Passes()
    {
        var group = new TestGroup(() => []);

        group.ValidateFiles(true);
        group.ValidateMethods();
    }

    [Fact(DisplayName = "Only application unit files require a Fact or Theory for the file check")]
    public void ValidateFiles_WithEmptyFile_AppliesTheSelectedConvention()
    {
        var group = new TestGroup(() => [new TestTarget(typeof(string), [], "EmptyTests.cs", [])]);

        group.ValidateFiles(false);
        Should.Throw<InvalidOperationException>(() => group.ValidateFiles(true)).Message.ShouldContain("EmptyTests.cs");
    }
}
