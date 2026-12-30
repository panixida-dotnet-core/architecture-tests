using PANiXiDA.Core.ArchitectureTests.Discovery;
using PANiXiDA.Core.ArchitectureTests.Validation;

namespace PANiXiDA.Core.ArchitectureTests.Profiles;

internal sealed record ArchitectureProfile(
    Layer[] RequiredLayers,
    int MinimumModules,
    Layer HostLayer,
    Layer? SharedLayer,
    string? ConfigurationNamespace)
{
    internal const string SourceDirectory = "src";

    private const string ConfigurationSuffix = "ModuleConfiguration";
    private const string SourceExtension = ".cs";
    private const string ModularDirectory = "Modules";
    private const string TemplateDirectory = "Module";
    private const string ModularName = "Modular";
    private const string TemplateName = "Template";

    internal static ArchitectureProfile Modular { get; } = new(
        [Layer.Contracts, Layer.Domain, Layer.Application, Layer.Infrastructure, Layer.Presentation],
        MinimumModules: 2,
        HostLayer: Layer.Host,
        SharedLayer: Layer.Common,
        ConfigurationNamespace: "Configurations.Modules");

    internal static ArchitectureProfile Template { get; } = new(
        [Layer.Domain, Layer.Application, Layer.Infrastructure, Layer.Presentation],
        MinimumModules: 1,
        HostLayer: Layer.Host,
        SharedLayer: null,
        ConfigurationNamespace: null);

    internal bool RequiresCommon => SharedLayer.HasValue;

    internal (string TypeName, string FilePath) ConfigurationFor(ProductionProject host, string module)
    {
        var name = module[(module.LastIndexOf('.') + 1)..] + ConfigurationSuffix;
        var directory = ConfigurationNamespace!.Replace('.', Path.DirectorySeparatorChar);
        return ($"{host.Name}.{ConfigurationNamespace}.{name}", Path.Combine(host.SourceRoot, host.Name, directory, name + SourceExtension));
    }

    internal static ArchitectureProfile Select(string source, string name)
    {
        return name switch
        {
            ModularName => Modular,
            TemplateName => Template,
            "" => IsTemplate(source) ? Template : Modular,
            _ => throw new ArgumentException($"Unknown architecture profile '{name}'.", nameof(name))
        };
    }

    internal bool AppliesTo(ArchitectureRule rule, int moduleCount)
    {
        return rule switch
        {
            ArchitectureRule.ContractsDependencies or ArchitectureRule.ContractsConsumers
                or ArchitectureRule.ContractsReferences or ArchitectureRule.ContractsReferenceConsumers
                or ArchitectureRule.ModuleApiImplementations => RequiredLayers.Contains(Layer.Contracts),
            ArchitectureRule.CommonDependencies or ArchitectureRule.CommonReferences => RequiresCommon,
            ArchitectureRule.HostConfigurations => ConfigurationNamespace != null,
            ArchitectureRule.ModuleIsolation => MinimumModules > 1 || moduleCount > 1,
            _ => true
        };
    }

    private static bool IsTemplate(string source)
    {
        return Directory.Exists(Path.Combine(source, TemplateDirectory))
            && !Directory.Exists(Path.Combine(source, ModularDirectory));
    }
}
