using PANiXiDA.Core.ArchitectureTests.Presentation.Http.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.Presentation.Http.Validation;

internal static class MappingUniqueness
{
    private const char KeySeparator = '|';

    internal static void Names(EndpointMapping[] mappings)
    {
        var violations = mappings.GroupBy(mapping => mapping.Name, StringComparer.Ordinal)
            .Where(group => group.Count() > 1)
            .Select(group => $"Endpoint name '{group.Key}' is used by " + string.Join(", ", group.Select(mapping =>
                $"{mapping.Endpoint} ({string.Join(',', mapping.Methods)} {mapping.Route})")));
        Validate(mappings, "Duplicate endpoint names", violations);
    }

    internal static void Routes(EndpointMapping[] mappings)
    {
        var violations = mappings.SelectMany(mapping => mapping.Methods.Select(method =>
                (Key: string.Join(KeySeparator, mapping.Version, method, mapping.Route), mapping.Endpoint)))
            .GroupBy(route => route.Key, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => $"Endpoint route '{group.Key}' is used by " + string.Join(", ", group.Select(route => route.Endpoint)));
        Validate(mappings, "Duplicate endpoint routes", violations);
    }

    private static void Validate(EndpointMapping[] mappings, string description, IEnumerable<string> violations)
    {
        if (mappings.Length == 0)
        {
            throw new InvalidOperationException("No endpoint mappings discovered in Presentation projects.");
        }

        var messages = violations.ToArray();
        if (messages.Length > 0)
        {
            throw new InvalidOperationException(description + ":" + Environment.NewLine + string.Join(Environment.NewLine, messages));
        }
    }
}
