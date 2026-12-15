using PANiXiDA.Core.ArchitectureTests.Domain.Validation;

namespace PANiXiDA.Core.ArchitectureTests.Domain;

/// <summary>Checks unit test source files against the types and methods declared in domain assemblies.</summary>
public sealed class DomainSuite
{
    private readonly DomainTest[] _tests;

    internal DomainSuite(DomainTest[] tests)
    {
        _tests = tests;
    }

    /// <summary>Discovers production modules and reads their expected unit test files once for both checks.</summary>
    public static DomainSuite Discover(string testDirectory, string root = "", string profile = "")
    {
        return DomainModules.Discover(testDirectory, root, profile).ReadTests();
    }

    /// <summary>Requires a matching file with at least one Fact or Theory for each concrete domain type.</summary>
    public void ValidateTestFiles()
    {
        Validate("Missing or empty Domain unit test files", _tests
            .Where(test => test.TestNames is null or { Length: 0 })
            .Select(test => $"{test.Type.FullName} must have a separate unit test file containing at least one Fact or Theory at '{test.RelativePath}'."));
    }

    /// <summary>Requires enough test method names for each accessible method group in existing files.</summary>
    public void ValidateTestMethods()
    {
        Validate("Missing Domain unit test methods", _tests.SelectMany(test => test.MissingMethods()));
    }

    private void Validate(string description, IEnumerable<string> violations)
    {
        if (_tests.Length == 0)
        {
            throw new InvalidOperationException("No concrete domain types discovered in production modules.");
        }

        var messages = violations.ToArray();
        if (messages.Length > 0)
        {
            throw new InvalidOperationException(description + ":" + Environment.NewLine + string.Join(Environment.NewLine, messages));
        }
    }
}
