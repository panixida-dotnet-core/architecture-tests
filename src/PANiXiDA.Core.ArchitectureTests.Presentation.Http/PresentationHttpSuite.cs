using PANiXiDA.Core.ArchitectureTests.Discovery;
using PANiXiDA.Core.ArchitectureTests.Presentation.Http.Discovery;
using PANiXiDA.Core.ArchitectureTests.Presentation.Http.Validation;

namespace PANiXiDA.Core.ArchitectureTests.Presentation.Http;

/// <summary>Checks aggregate endpoint groups in the corresponding Presentation assemblies.</summary>
public sealed class PresentationHttpSuite
{
    private readonly PresentationModule[] _modules;

    internal PresentationHttpSuite(PresentationModule[] modules)
    {
        _modules = modules;
    }

    /// <summary>Loads Domain and Presentation layers for complete modules of the selected profile.</summary>
    public static PresentationHttpSuite Discover(string testDirectory, string root = "", string profile = "")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(testDirectory);
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(profile);
        var modules = RuntimeModule.Discover(testDirectory, root, profile);
        return new PresentationHttpSuite([.. modules.Where(module => module.Projects.IsComplete(module.Name))
            .Select(PresentationModule.Load)]);
    }

    /// <summary>Requires at least one aggregate overall and one matching group per aggregate in its own module.</summary>
    public void ValidateEndpointGroups()
    {
        if (!_modules.Any(module => module.Aggregates.Length > 0))
        {
            throw new InvalidOperationException("No aggregate roots discovered in production modules.");
        }

        var violations = _modules.SelectMany(EndpointGroups.Violations).ToArray();
        if (violations.Length > 0)
        {
            throw new InvalidOperationException(string.Join(Environment.NewLine, violations));
        }
    }
}
