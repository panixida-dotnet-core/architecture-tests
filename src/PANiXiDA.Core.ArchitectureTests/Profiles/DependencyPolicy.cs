using PANiXiDA.Core.ArchitectureTests.Discovery;
using PANiXiDA.Core.ArchitectureTests.Validation;

namespace PANiXiDA.Core.ArchitectureTests.Profiles;

internal static class DependencyPolicy
{
    internal static readonly Layer[] InternalLayers =
        [Layer.Domain, Layer.Application, Layer.Infrastructure, Layer.Presentation];

    internal static readonly Layer[] ForbiddenConsumers = [Layer.Domain, Layer.Application, Layer.Common];

    internal static readonly Dictionary<ArchitectureRule, (Layer Source, Layer[] Forbidden)> TypeRules = new()
    {
        [ArchitectureRule.ContractsDependencies] = (Layer.Contracts, [.. InternalLayers, Layer.Host, Layer.Common]),
        [ArchitectureRule.CommonDependencies] = (Layer.Common, [.. InternalLayers, Layer.Contracts, Layer.Host]),
        [ArchitectureRule.DomainDependencies] = (Layer.Domain,
            [Layer.Contracts, Layer.Application, Layer.Infrastructure, Layer.Presentation, Layer.Host, Layer.Common]),
        [ArchitectureRule.ApplicationDependencies] = (Layer.Application,
            [Layer.Contracts, Layer.Infrastructure, Layer.Presentation, Layer.Host]),
        [ArchitectureRule.InfrastructureDependencies] = (Layer.Infrastructure, [Layer.Presentation, Layer.Host]),
        [ArchitectureRule.PresentationDependencies] = (Layer.Presentation, [Layer.Domain, Layer.Infrastructure, Layer.Host])
    };

    internal static bool CanUseContracts(Layer layer)
    {
        return layer is Layer.Infrastructure or Layer.Presentation or Layer.Host;
    }

    internal static bool Allows(ProductionProject source, string target, string? common)
    {
        if (source.Layer is Layer.Contracts or Layer.Domain)
        {
            return false;
        }

        if (target == common)
        {
            return true;
        }

        if (ProductionProject.IdentifyLayer(target) == Layer.Contracts)
        {
            return CanUseContracts(source.Layer);
        }

        return source.Layer switch
        {
            Layer.Application => target == $"{source.Prefix}.{Layer.Domain}",
            Layer.Infrastructure => target == $"{source.Prefix}.{Layer.Domain}" || target == $"{source.Prefix}.{Layer.Application}",
            Layer.Presentation => target == $"{source.Prefix}.{Layer.Application}",
            _ => false
        };
    }
}
