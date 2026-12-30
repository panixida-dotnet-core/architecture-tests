using PANiXiDA.Core.ArchitectureTests.Presentation.Http.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.Presentation.Http.Validation;

internal static class GroupAuthorization
{
    internal static void Validate(BoundMapping[] mappings)
    {
        if (mappings.Length == 0)
        {
            throw new InvalidOperationException("No endpoint mappings discovered in Presentation projects.");
        }

        var violations = mappings.SelectMany(mapping => mapping.Source.Authorization
            .Intersect(mapping.GroupAuthorization, StringComparer.Ordinal)
            .Select(declaration => $"{mapping.Source.RelativePath}:{mapping.Source.LineNumber}: "
                + $"{mapping.Endpoint.FullName} repeats group authorization '{declaration}'.")).ToArray();
        if (violations.Length > 0)
        {
            throw new InvalidOperationException("Duplicate endpoint group authorization:" + Environment.NewLine
                + string.Join(Environment.NewLine, violations));
        }
    }
}
