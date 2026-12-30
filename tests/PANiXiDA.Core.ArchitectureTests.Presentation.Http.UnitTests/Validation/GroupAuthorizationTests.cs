using PANiXiDA.Core.ArchitectureTests.Presentation.Http.Discovery;
using PANiXiDA.Core.ArchitectureTests.Presentation.Http.Validation;

namespace PANiXiDA.Core.ArchitectureTests.Presentation.Http.UnitTests.Validation;

public sealed class GroupAuthorizationTests
{
    private const string Dynamic = "RequireAuthorization(GetPolicy())";

    [Fact(DisplayName = "Authorization validation requires mappings and reports each duplicate once at the mapping location")]
    public void Validate_WithMatchingDynamicPolicies_ReportsLocation()
    {
        var mapping = Bound([Dynamic, Dynamic], [Dynamic]);

        var error = Should.Throw<InvalidOperationException>(() => GroupAuthorization.Validate([mapping]));

        error.Message.ShouldBe("Duplicate endpoint group authorization:" + Environment.NewLine
            + $"src/Read.cs:17: {typeof(Read).FullName} repeats group authorization '{Dynamic}'.");
        Should.Throw<InvalidOperationException>(() => GroupAuthorization.Validate([])).Message.ShouldContain("No endpoint mappings");
    }

    [Fact(DisplayName = "Missing group declarations and different policies are allowed including case differences")]
    public void Validate_WithDifferentDeclarations_Passes()
    {
        var different = Bound([Dynamic], ["RequireAuthorization(getPolicy())", "AllowAnonymous()"]);

        Should.NotThrow(() => GroupAuthorization.Validate([different, Bound([Dynamic], []), Bound([], [Dynamic])]));
    }

    private static BoundMapping Bound(string[] endpoint, string[] group)
    {
        var source = new MappingSource(nameof(Read), 0, [], null)
        {
            Authorization = endpoint,
            RelativePath = "src/Read.cs",
            LineNumber = 17
        };
        return new BoundMapping(source, typeof(Read), typeof(GroupAuthorizationTests), group);
    }

    private sealed class Read;
}
