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

    internal static Layer[] RequiredTargets(Layer source)
    {
        return source switch
        {
            Layer.Application => [Layer.Domain],
            Layer.Infrastructure => [Layer.Domain, Layer.Application],
            Layer.Presentation => [Layer.Application],
            _ => []
        };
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

        return RequiredTargets(source.Layer).Any(layer => target == $"{source.Prefix}.{layer}");
    }
}
