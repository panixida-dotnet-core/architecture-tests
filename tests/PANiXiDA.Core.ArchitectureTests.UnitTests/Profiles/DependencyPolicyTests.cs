using PANiXiDA.Core.ArchitectureTests.Discovery;
using PANiXiDA.Core.ArchitectureTests.Profiles;

namespace PANiXiDA.Core.ArchitectureTests.UnitTests.Profiles;

public sealed class DependencyPolicyTests
{
    private const string Common = "Shop.Common";

    [Theory(DisplayName = "Required references include only the module's own mandatory layers")]
    [InlineData("Contracts")]
    [InlineData("Domain")]
    [InlineData("Common")]
    [InlineData("Host")]
    [InlineData("Application", "Domain")]
    [InlineData("Infrastructure", "Domain", "Application")]
    [InlineData("Presentation", "Application")]
    public void RequiredTargets_ForEachLayer_ReturnsOnlyMandatoryLayers(string layer, params string[] expected)
    {
        DependencyPolicy.RequiredTargets(Enum.Parse<Layer>(layer)).Select(target => target.ToString()).ShouldBe(expected);
    }

    [Theory(DisplayName = "Direct module dependencies follow the ownership and layer matrix")]
    [InlineData("Contracts", "")]
    [InlineData("Domain", "")]
    [InlineData("Application", "Shop.A.Domain,Shop.Common")]
    [InlineData("Infrastructure", "Shop.A.Domain,Shop.A.Application,Shop.A.Contracts,Shop.B.Contracts,Shop.Common")]
    [InlineData("Presentation", "Shop.A.Application,Shop.A.Contracts,Shop.B.Contracts,Shop.Common")]
    public void Allows_ForEachLayer_MatchesOnlyAllowedTargets(string layerName, string allowed)
    {
        var layer = Enum.Parse<Layer>(layerName);
        var source = new ProductionProject($"Shop.A.{layerName}.csproj", ".", layer, []);
        string[] targets =
        [
            Common, "Shop.Host", "Shop.A.Contracts", "Shop.B.Contracts", "Shop.A.Domain", "Shop.B.Domain",
            "Shop.A.Application", "Shop.B.Application", "Shop.A.Infrastructure", "Shop.A.Presentation", "Tools"
        ];

        foreach (var target in targets)
        {
            DependencyPolicy.Allows(source, target, Common).ShouldBe(allowed.Split(',').Contains(target), target);
        }
    }

    [Fact(DisplayName = "The module matrix does not grant privileges to unclassified projects")]
    public void Allows_ForUnknownSource_DeniesInternalTargets()
    {
        var source = new ProductionProject("Shop.Tools.csproj", ".", Layer.Other, []);

        DependencyPolicy.Allows(source, "Shop.A.Application", null).ShouldBeFalse();
    }
}
