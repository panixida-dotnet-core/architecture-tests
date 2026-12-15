using Humanizer;
using PANiXiDA.Core.ArchitectureTests.Presentation.Http.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.Presentation.Http.Validation;

internal static class EndpointGroups
{
    private const string FeatureNamespace = "Features";
    private const string GroupSuffix = "Endpoints";

    internal static IEnumerable<string> Violations(PresentationModule module)
    {
        foreach (var aggregate in module.Aggregates)
        {
            var feature = aggregate.Name.Pluralize(inputIsKnownToBeSingular: true);
            var expected = $"{module.AssemblyName}.{FeatureNamespace}.{feature}.{feature}{GroupSuffix}";
            var count = module.Groups.Count(group => group.FullName == expected);
            if (count != 1)
            {
                yield return $"{aggregate.FullName} must have endpoint group '{expected}'. Expected exactly one, found {count}.";
            }
        }
    }
}
