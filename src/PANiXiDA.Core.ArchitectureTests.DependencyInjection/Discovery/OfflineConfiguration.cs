using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace PANiXiDA.Core.ArchitectureTests.DependencyInjection.Discovery;

internal static class OfflineConfiguration
{
    private const string SettingsFile = "appsettings.json";
    private const string ConnectionStrings = "ConnectionStrings";
    private const string PostgreSql = "PostgreSql";
    private const string StorageSection = "S3Storage";
    private const string BucketName = "BucketName";
    private const string TestDatabase = "Host=127.0.0.1;Port=1;Database=architecture_tests;Pooling=false";
    private const string TestBucket = "architecture-tests";
    private const StringComparison Comparison = StringComparison.OrdinalIgnoreCase;

    internal static IConfiguration Create(string? hostProject, IConfiguration overrides)
    {
        var settings = hostProject is null ? null : Path.Combine(Path.GetDirectoryName(hostProject)!, SettingsFile);
        if (!File.Exists(settings))
        {
            return overrides;
        }

        using var stream = File.OpenRead(settings);
        using var document = JsonDocument.Parse(stream, new JsonDocumentOptions
        {
            AllowTrailingCommas = true,
            CommentHandling = JsonCommentHandling.Skip
        });
        var configuration = new ConfigurationBuilder().AddInMemoryCollection().Build();
        AddDefaults(document.RootElement, configuration);
        foreach (var pair in overrides.AsEnumerable())
        {
            configuration[pair.Key] = pair.Value;
        }

        return configuration;
    }

    private static void AddDefaults(JsonElement section, IConfiguration configuration)
    {
        foreach (var property in section.EnumerateObject())
        {
            var target = configuration.GetSection(property.Name);
            if (property.Value.ValueKind == JsonValueKind.Object)
            {
                AddDefaults(property.Value, target);
            }
            else if (property.Value.ValueKind is JsonValueKind.String or JsonValueKind.Null)
            {
                AddPlaceholder(target);
            }
        }
    }

    private static void AddPlaceholder(IConfigurationSection target)
    {
        var path = target.Path.Split(ConfigurationPath.KeyDelimiter);
        if (path is [var group, var name] && group.Equals(ConnectionStrings, Comparison) && name.Contains(PostgreSql, Comparison))
        {
            target.Value = TestDatabase;
        }
        else if (path is [.., var storage, var bucket] && storage.Equals(StorageSection, Comparison) && bucket.Equals(BucketName, Comparison))
        {
            target.Value = TestBucket;
        }
    }
}
