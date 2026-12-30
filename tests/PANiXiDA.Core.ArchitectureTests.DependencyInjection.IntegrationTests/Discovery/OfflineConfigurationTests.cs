using Microsoft.Extensions.Configuration;
using PANiXiDA.Core.ArchitectureTests.DependencyInjection.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.DependencyInjection.IntegrationTests.Discovery;

public sealed class OfflineConfigurationTests : IDisposable
{
    private const string Database = "ConnectionStrings:StorePostgreSql";
    private const string Bucket = "Store:S3Storage:BucketName";
    private const string Settings = "appsettings.json";
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory();
    private readonly IConfiguration _overrides = new DependencyInjectionOptions().Configuration;

    private string Host => Path.Combine(_directory.FullName, "Shop.Host.csproj");

    [Fact(DisplayName = "Only conventional key paths contribute placeholders, regardless of configuration values")]
    public void Create_WithHostSettings_DiscardsSecretsEndpointsAndUnrelatedValues()
    {
        File.WriteAllText(Path.Combine(_directory.FullName, Settings), """
            {
              "Name": "private",
              "ConnectionStrings": { "StorePostgreSQL": "private", "Redis": "private" },
              "Store": {
                "S3Storage": { "BucketName": "private", "AccessKey": "private", "Region": 5 },
                "Other": { "BucketName": "private" }
              },
              "Secondary:S3Storage:BucketName": "private",
              "Nested": { "ConnectionStrings": { "StorePostgreSql": "private" } },
              "Features": ["private"],
            }
            """);

        var configuration = OfflineConfiguration.Create(Host, _overrides);

        configuration[Database].ShouldBe("Host=127.0.0.1;Port=1;Database=architecture_tests;Pooling=false");
        configuration[Bucket].ShouldBe("architecture-tests");
        configuration["Secondary:S3Storage:BucketName"].ShouldBe(configuration[Bucket]);
        configuration.AsEnumerable().Count(pair => pair.Value != null).ShouldBe(3);
        _overrides.AsEnumerable().ShouldBeEmpty();
    }

    [Fact(DisplayName = "Null deployment slots still supply offline registration values")]
    public void Create_WithNullConnectionAndBucket_UsesPlaceholders()
    {
        File.WriteAllText(Path.Combine(_directory.FullName, Settings), """
            {
              "ConnectionStrings": { "StorePostgreSql": null },
              "Store": { "S3Storage": { "BucketName": null, "AccessKey": null } }
            }
            """);

        var configuration = OfflineConfiguration.Create(Host, _overrides);

        configuration[Database].ShouldNotBeNullOrWhiteSpace();
        configuration[Bucket].ShouldNotBeNullOrWhiteSpace();
        configuration["Store:S3Storage:AccessKey"].ShouldBeNull();
    }

    [Fact(DisplayName = "Explicit settings override defaults without mutating the caller's configuration")]
    public void Create_WithOverrides_PreservesExplicitValues()
    {
        File.WriteAllText(Path.Combine(_directory.FullName, Settings), """
            { "ConnectionStrings:StorePostgreSql": "ignored", "Store:S3Storage:BucketName": "ignored" }
            """);
        _overrides[Database] = "explicit";

        var configuration = OfflineConfiguration.Create(Host, _overrides);

        configuration[Database].ShouldBe("explicit");
        configuration[Bucket].ShouldNotBeNullOrWhiteSpace();
        _overrides[Bucket].ShouldBeNull();
    }

    [Fact(DisplayName = "Missing Host settings preserve caller configuration without searching other files")]
    public void Create_WithoutBaseSettings_IgnoresEnvironmentSpecificFiles()
    {
        File.WriteAllText(Path.Combine(_directory.FullName, "appsettings.Development.json"), """
            { "ConnectionStrings:StorePostgreSql": "private" }
            """);
        _overrides[Bucket] = "custom";

        OfflineConfiguration.Create(null, _overrides).ShouldBeSameAs(_overrides);
        OfflineConfiguration.Create(Host, _overrides).ShouldBeSameAs(_overrides);
        _overrides[Database].ShouldBeNull();
        _overrides[Bucket].ShouldBe("custom");
    }

    [Fact(DisplayName = "Invalid Host settings surface the JSON parse error")]
    public void Create_WithMalformedSettings_ReportsFailure()
    {
        File.WriteAllText(Path.Combine(_directory.FullName, Settings), "{");

        Should.Throw<System.Text.Json.JsonException>(() => OfflineConfiguration.Create(Host, _overrides));
    }

    public void Dispose() => _directory.Delete(true);
}
