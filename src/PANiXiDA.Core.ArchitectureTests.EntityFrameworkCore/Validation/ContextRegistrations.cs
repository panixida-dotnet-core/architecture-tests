using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Validation;

internal static class ContextRegistrations
{
    internal static IEnumerable<string> Check(PersistenceModule module, EntityFrameworkOptions options)
    {
        var contexts = PersistenceTypes.Contexts(module);
        if (contexts.Length == 0)
        {
            return [];
        }

        var services = options.CreateServices(module.Infrastructure, options.Configuration);
        return contexts
            .Where(context => !services.Any(descriptor => descriptor.ServiceType == context))
            .Select(context => $"{context.FullName} must be registered in module services.");
    }
}
