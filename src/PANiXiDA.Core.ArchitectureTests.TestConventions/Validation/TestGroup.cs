namespace PANiXiDA.Core.ArchitectureTests.TestConventions.Validation;

internal sealed class TestGroup(string description, Func<IEnumerable<TestTarget>> discover)
{
    private readonly Lazy<TestTarget[]> _targets = new(() => [.. discover().OrderBy(target => target.Type.FullName, StringComparer.Ordinal)]);

    internal void ValidateFiles(bool requireTest)
    {
        Validate(_targets.Value.Where(target => target.Names is null || (requireTest && target.Names.Length == 0))
            .Select(target => $"{target.Type.FullName} requires '{target.RelativePath}'{(requireTest ? " with a Fact or Theory" : string.Empty)}."));
    }

    internal void ValidateMethods()
    {
        Validate(_targets.Value.SelectMany(target => target.MissingMethods()));
    }

    private void Validate(IEnumerable<string> violations)
    {
        if (_targets.Value.Length == 0)
        {
            throw new InvalidOperationException($"No {description} discovered in production modules.");
        }

        var missing = violations.ToArray();
        if (missing.Length > 0)
        {
            throw new InvalidOperationException(string.Join(Environment.NewLine, missing));
        }
    }
}
