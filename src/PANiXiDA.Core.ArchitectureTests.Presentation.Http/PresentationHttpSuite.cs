using PANiXiDA.Core.ArchitectureTests.Discovery;
using PANiXiDA.Core.ArchitectureTests.Presentation.Http.Discovery;
using PANiXiDA.Core.ArchitectureTests.Presentation.Http.Validation;

namespace PANiXiDA.Core.ArchitectureTests.Presentation.Http;

/// <summary>Checks aggregate endpoint groups and mapped HTTP endpoints.</summary>
public sealed class PresentationHttpSuite
{
    private readonly PresentationModule[] _modules;
    private readonly Lazy<Task<MappingInventory>> _inventory;
    private readonly Lazy<Task<EndpointMapping[]>> _mappings;

    internal PresentationHttpSuite(PresentationModule[] modules, string source, IEnumerable<string> projects)
    {
        _modules = modules;
        _inventory = new Lazy<Task<MappingInventory>>(() => MappingInventory.DiscoverAsync(source, modules, projects));
        _mappings = new Lazy<Task<EndpointMapping[]>>(async () =>
            [.. (await _inventory.Value.ConfigureAwait(false)).Mappings.Value.Select(EndpointMapping.Create)]);
    }

    /// <summary>Loads Domain and Presentation layers for complete modules of the selected profile.</summary>
    public static PresentationHttpSuite Discover(string testDirectory, string root = "", string profile = "")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(testDirectory);
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(profile);
        var modules = RuntimeModule.Discover(testDirectory, root, profile);
        var catalog = modules[0].Projects;
        var complete = modules.Where(module => catalog.IsComplete(module.Name));
        var projects = catalog.Projects.Values.Where(project => project.Layer != catalog.Profile.HostLayer);
        return new PresentationHttpSuite([.. complete.Select(PresentationModule.Load)], catalog.Projects.Values.First().SourceRoot,
            projects.Select(project => project.FilePath));
    }

    /// <summary>Requires Core AddHttp and UseHttp calls to reside in the Host project.</summary>
    public async Task ValidateHttpPipelineAsync()
    {
        var violations = (await _inventory.Value.ConfigureAwait(false)).PipelineViolations;
        if (violations.Length > 0)
        {
            throw new InvalidOperationException(string.Join(Environment.NewLine, violations));
        }
    }

    /// <summary>Reports endpoint authorization declarations repeated from their own group.</summary>
    public async Task ValidateGroupAuthorizationAsync()
    {
        GroupAuthorization.Validate((await _inventory.Value.ConfigureAwait(false)).Mappings.Value);
    }

    /// <summary>Requires unique endpoint names across all modules, HTTP methods and API versions.</summary>
    public async Task ValidateEndpointNamesAsync()
    {
        MappingUniqueness.Names(await _mappings.Value.ConfigureAwait(false));
    }

    /// <summary>Requires a unique combination of API version, HTTP method and full route.</summary>
    public async Task ValidateEndpointRoutesAsync()
    {
        MappingUniqueness.Routes(await _mappings.Value.ConfigureAwait(false));
    }

    /// <summary>Requires one matching group per aggregate in its own module.</summary>
    public void ValidateEndpointGroups()
    {
        var violations = _modules.SelectMany(EndpointGroups.Violations).ToArray();
        if (violations.Length > 0)
        {
            throw new InvalidOperationException(string.Join(Environment.NewLine, violations));
        }
    }
}
