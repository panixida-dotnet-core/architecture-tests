namespace PANiXiDA.Core.ArchitectureTests.Profiles;

internal sealed record ArchitectureProfile(
    Layer[] RequiredLayers,
    int MinimumModules,
    bool RequiresCommon,
    string? ConfigurationNamespace)
{
    internal const string SourceDirectory = "src";

    private const string ModularDirectory = "Modules";
    private const string TemplateDirectory = "Module";
    private const string ModularName = "Modular";
    private const string TemplateName = "Template";

    internal static ArchitectureProfile Modular { get; } = new(
        [Layer.Contracts, Layer.Domain, Layer.Application, Layer.Infrastructure, Layer.Presentation],
        MinimumModules: 2,
        RequiresCommon: true,
        ConfigurationNamespace: "Configurations.Modules");

    internal static ArchitectureProfile Template { get; } = new(
        [Layer.Domain, Layer.Application, Layer.Infrastructure, Layer.Presentation],
        MinimumModules: 1,
        RequiresCommon: false,
        ConfigurationNamespace: null);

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

    private static bool IsTemplate(string source)
    {
        return Directory.Exists(Path.Combine(source, TemplateDirectory))
            && !Directory.Exists(Path.Combine(source, ModularDirectory));
    }
}
