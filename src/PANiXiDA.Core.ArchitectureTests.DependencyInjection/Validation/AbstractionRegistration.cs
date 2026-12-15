using Microsoft.Extensions.DependencyInjection;

namespace PANiXiDA.Core.ArchitectureTests.DependencyInjection.Validation;

internal sealed record AbstractionRegistration(Type Contract, Type Implementation, IServiceCollection Services)
{
    internal bool IsRegistered => Services.Any(descriptor => descriptor.ServiceType == Contract
        && (descriptor.ImplementationType == Implementation || descriptor.ImplementationInstance?.GetType() == Implementation));
}
