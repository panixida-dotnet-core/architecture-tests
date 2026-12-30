using System.IO.Compression;
using System.Xml.Linq;
using PANiXiDA.Core.ArchitectureTests.IntegrationTests.Fixtures;

namespace PANiXiDA.Core.ArchitectureTests.IntegrationTests.Build;

public sealed class ArchitectureChecksTests
{
    private const string PackageId = "PANiXiDA.Core.ArchitectureTests";
    private const string ExtensionId = PackageId + ".EntityFrameworkCore";
    private const string DomainId = PackageId + ".Domain";
    private const string ApplicationId = PackageId + ".Application";
    private const string HttpId = PackageId + ".Presentation.Http";
    private const string ConventionsId = PackageId + ".TestConventions";
    private const string RegistrationId = PackageId + ".DependencyInjection";
    private const string Solution = PackageId + ".slnx";
    private const string GeneratedFile = "PANiXiDA.ArchitectureChecks.g.cs";
    private const string Project = "Checks.csproj";
    private const string PackageVersions = "Directory.Packages.props";
    private const string NuGetSource = "https://api.nuget.org/v3/index.json";

    [Fact(DisplayName = "A real package reference registers fifteen checks once without project references or a solution")]
    public async Task PackageReference_WithAnExistingTestProject_SupportsCleanAndRepeatedBuilds()
    {
        using var repository = new SampleRepository("Consumer");
        AddExternalBaseType(repository);
        repository.AddDependency("Orders.Presentation", "Orders.Contracts");
        File.WriteAllText(Path.Combine(repository.ProjectDirectory("Orders.Contracts"), "IApi.cs"), "public interface IApi;");
        File.WriteAllText(Path.Combine(repository.ProjectDirectory("Orders.Presentation"), "Service.cs"), "internal sealed class Service : IApi;");
        var feed = Path.Combine(repository.Root, "feed");
        var version = await PackAsync(feed);
        await CheckConsumerAsync(repository, feed, version);
        Directory.GetFiles(repository.Tests, "Microsoft.Extensions.Hosting.Abstractions.dll", SearchOption.AllDirectories).ShouldBeEmpty();

        var production = Directory.CreateDirectory(Path.Combine(repository.Root, "tool")).FullName;
        File.WriteAllText(Path.Combine(production, "Tool.csproj"), $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <ItemGroup>
                <PackageReference Include="{PackageId}" Version="{version}" />
              </ItemGroup>
            </Project>
            """);
        await DotNet.RunAsync(production, "build", "--source", feed, "--source", NuGetSource);
        Directory.GetFiles(production, GeneratedFile, SearchOption.AllDirectories).ShouldBeEmpty();
    }

    [Theory(DisplayName = "All seven packages support a single empty module and a full modular application")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PackageReference_WithRuntimeExtensions_RunsAllApplicableChecks(bool starter)
    {
        using var repository = new SampleRepository("Store", singleModule: starter);
        var feed = Path.Combine(repository.Root, "feed");
        var version = await PackAsync(feed);
        File.Copy(Path.Combine(FindRoot(), PackageVersions), Path.Combine(repository.Root, PackageVersions));
        ConventionConsumer.AddSolution(repository);
        if (!starter)
        {
            AddFeatures(repository);
        }

        var references = new XElement("ProjectReference", new XAttribute("Include", "../../src/**/*.csproj"));
        var extensions = new[] { ExtensionId, DomainId, ConventionsId, RegistrationId, HttpId, ApplicationId }.Select(id => new XElement("PackageReference",
            new XAttribute("Include", id), new XAttribute("VersionOverride", version), new XAttribute("PrivateAssets", "all")));

        await CheckConsumerAsync(repository, feed, version, references, string.Join(Environment.NewLine, extensions), starter);

        Directory.GetFiles(Path.Combine(repository.Tests, "bin"), "Microsoft.CodeAnalysis.Workspaces.MSBuild.BuildHost.dll",
            SearchOption.AllDirectories).Length.ShouldBe(1);
        Directory.GetFiles(repository.Tests, "PANiXiDA.DomainChecks.g.cs", SearchOption.AllDirectories).Length.ShouldBe(1);
        Directory.GetFiles(repository.Tests, "PANiXiDA.EntityFrameworkChecks.g.cs", SearchOption.AllDirectories).Length.ShouldBe(1);
    }

    [Fact(DisplayName = "A test project using only xunit.v3.mtp-v2 does not register architecture checks")]
    public async Task PackageReference_WithoutDirectXunitV3Reference_SkipsGeneration()
    {
        using var repository = new SampleRepository("Consumer");
        var feed = Path.Combine(repository.Root, "feed");
        var version = await PackAsync(feed);
        File.WriteAllText(Path.Combine(repository.Tests, Project), $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <OutputType>Exe</OutputType>
                <IsTestProject>true</IsTestProject>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="xunit.v3.mtp-v2" Version="4.0.0" />
                <PackageReference Include="{PackageId}" Version="{version}" PrivateAssets="all" />
              </ItemGroup>
            </Project>
            """);

        await DotNet.RunAsync(repository.Tests, "build", "--source", feed, "--source", NuGetSource);

        Directory.GetFiles(repository.Tests, GeneratedFile, SearchOption.AllDirectories).ShouldBeEmpty();
    }

    [Theory(DisplayName = "Architecture checks can read Host when a project reference disables copying its output")]
    [InlineData("ReferenceOutputAssembly")]
    [InlineData("Private")]
    public async Task PackageReference_WithNonCopyingHostReference_CopiesHostAssembly(string metadata)
    {
        using var repository = new SampleRepository("Consumer");
        var feed = Path.Combine(repository.Root, "feed");
        var version = await PackAsync(feed);
        var host = Directory.GetFiles(repository.Host, "*.csproj").Single();
        var reference = new XElement("ProjectReference",
            new XAttribute("Include", Path.GetRelativePath(repository.Tests, host)),
            new XAttribute(metadata, false));

        await CheckConsumerAsync(repository, feed, version, reference);
    }

    private static async Task CheckConsumerAsync(SampleRepository repository, string feed, string version, XElement? reference = null,
        string? extensions = null, bool starter = false)
    {
        File.WriteAllText(Path.Combine(repository.Tests, Project), $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <OutputType>Exe</OutputType>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="xunit.v3" />
                <PackageReference Include="Microsoft.Testing.Extensions.TrxReport" />
                <PackageReference Include="{PackageId}" VersionOverride="{version}" PrivateAssets="all" />
                {reference}
                {extensions}
              </ItemGroup>
            </Project>
            """);
        File.Copy(Path.Combine(FindRoot(), PackageVersions), Path.Combine(repository.Tests, PackageVersions));

        await DotNet.RunAsync(repository.Tests, "restore", "--source", feed, "--source", NuGetSource);
        await DotNet.RunAsync(repository.Tests, "build", "--no-restore");
        await DotNet.RunAsync(repository.Tests, "build", "--no-restore");
        var nested = Directory.CreateDirectory(Path.Combine(repository.Tests, "nested")).FullName;
        await DotNet.RunAsync(nested, "test", "--project", Path.Combine(repository.Tests, Project), "--no-build",
            "--results-directory", nested, "--report-trx", "--report-trx-filename", "tests.trx");

        var generated = Directory.GetFiles(repository.Tests, GeneratedFile, SearchOption.AllDirectories).Single();
        const string ModuleApiCheck = "ModuleApis_Should_BeImplementedInOwningPresentation_When_ApiContractsAreDeclared";
        File.ReadAllText(generated).ShouldContain(ModuleApiCheck);
        var results = XDocument.Load(Path.Combine(nested, "tests.trx")).Descendants()
            .Where(element => element.Name.LocalName == "UnitTestResult").ToArray();
        var expected = extensions is null ? 15 : 38;
        results.Length.ShouldBe(expected);
        results.Select(result => result.Attribute("testName")!.Value).Distinct().Count().ShouldBe(expected);
        var skipped = results.Where(result => result.Attribute("outcome")!.Value == "NotExecuted").ToArray();
        skipped.Length.ShouldBe(starter ? 1 : 0);
        if (starter)
        {
            skipped.Single().Attribute("testName")!.Value.ShouldBe("Module layers should not depend on other module internals when validated");
        }

        results.Except(skipped).ShouldAllBe(result => result.Attribute("outcome")!.Value == "Passed");
    }

    private static void AddFeatures(SampleRepository repository)
    {
        PersistenceConsumer.AddPersistence(repository);
        ConventionConsumer.AddTests(repository);
        var domainTests = Directory.CreateDirectory(Path.Combine(repository.Root, "tests", "Modules", "Orders",
            "Store.Orders.UnitTests", "Domain"));
        File.WriteAllText(Path.Combine(domainTests.FullName, "OrderTests.cs"), """
            class OrderTests
            {
                [Fact] public void GetDomainEvents_Should_ReturnEvents() { }
                [Theory] public void ClearDomainEvents_Should_RemoveEvents() { }
            }
            """);
    }

    private static void AddExternalBaseType(SampleRepository repository)
    {
        var project = Directory.GetFiles(repository.Host, "*.csproj").Single();
        var xml = XDocument.Load(project);
        xml.Root!.Add(new XElement("ItemGroup",
            new XElement("PackageReference", new XAttribute("Include", "Microsoft.Extensions.Hosting.Abstractions"),
                new XAttribute("Version", "10.0.0"))));
        xml.Save(project);
        File.WriteAllText(Path.Combine(repository.Host, "Configurations", "Modules", "OrdersModuleConfiguration.cs"), """
            namespace Consumer.Host.Configurations.Modules;
            public abstract class OrdersModuleConfiguration : Microsoft.Extensions.Hosting.BackgroundService;
            """);
    }

    private static async Task<string> PackAsync(string feed)
    {
        var version = $"1.0.0-test.{Guid.NewGuid():N}";
        await DotNet.RunAsync(FindRoot(), "pack", Solution,
            "--configuration", "Release", "--output", feed, $"-p:PackageVersion={version}");
        var packages = Directory.GetFiles(feed, "*.nupkg");
        packages.Length.ShouldBe(7);
        var core = packages.Single(path => char.IsDigit(Path.GetFileName(path)[PackageId.Length + 1]));
        var coreVersion = InspectPackage(core);
        InspectExtension(Package(ExtensionId), coreVersion, ExtensionId, "EntityFrameworkChecks");
        InspectExtension(Package(DomainId), coreVersion, DomainId, "DomainChecks");
        InspectExtension(Package(ConventionsId), coreVersion, ConventionsId, "TestConventionsChecks");
        InspectExtension(Package(RegistrationId), coreVersion, RegistrationId, "DependencyInjectionChecks");
        InspectExtension(Package(ApplicationId), coreVersion, ApplicationId, "ApplicationChecks");
        InspectExtension(Package(HttpId), coreVersion, HttpId, "PresentationHttpChecks");
        return coreVersion;

        string Package(string id) => Path.Combine(feed, $"{id}.{coreVersion}.nupkg");
    }

    private static void InspectExtension(string package, string version, string id, string template)
    {
        using var archive = ZipFile.OpenRead(package);
        archive.GetEntry($"build/{id}.targets").ShouldNotBeNull();
        archive.GetEntry($"build/{template}.cs.txt").ShouldNotBeNull();
        archive.GetEntry($"lib/net10.0/{id}.dll").ShouldNotBeNull();
        archive.GetEntry("README.md").ShouldNotBeNull();
        archive.GetEntry("icon.png").ShouldNotBeNull();
        using var stream = archive.GetEntry($"{id}.nuspec")!.Open();
        var metadata = XDocument.Load(stream);
        metadata.Descendants().Single(element => element.Name.LocalName == "version").Value.ShouldBe(version);
        var dependency = metadata.Descendants().Single(element => element.Attribute("id")?.Value == PackageId);
        dependency.Attribute("version")!.Value.ShouldBe(version);
        var dependencies = metadata.Descendants().Where(element => element.Name.LocalName == "dependency")
            .Select(element => element.Attribute("id")!.Value).ToArray();
        const string roslyn = "Microsoft.CodeAnalysis.CSharp";
        if (id == DomainId)
        {
            dependencies.ShouldContain(roslyn);
            dependencies.ShouldAllBe(name => name == roslyn || name == PackageId || name == "TngTech.ArchUnitNET");
        }
        else if (id == ApplicationId)
        {
            dependencies.ShouldContain("PANiXiDA.Core.Application");
            dependencies.ShouldNotContain(ExtensionId);
            dependencies.ShouldNotContain("PANiXiDA.Core.Infrastructure.Persistence.Ef");
        }
        else if (id == HttpId)
        {
            dependencies.ShouldContain("Humanizer.Core");
            dependencies.ShouldContain("Microsoft.CodeAnalysis.CSharp.Workspaces");
            dependencies.ShouldContain("Microsoft.CodeAnalysis.Workspaces.MSBuild");
            dependencies.ShouldNotContain(ExtensionId);
            dependencies.ShouldNotContain(DomainId);
        }
        else if (id == ExtensionId)
        {
            dependencies.ShouldContain(roslyn);
            dependencies.ShouldContain(RegistrationId);
        }
        else
        {
            dependencies.ShouldNotContain(ExtensionId);
            dependencies.ShouldNotContain("PANiXiDA.Core.Infrastructure.Persistence.Ef");
            if (id == ConventionsId)
            {
                dependencies.ShouldContain(DomainId);
                dependencies.ShouldContain(roslyn);
            }
            else
            {
                dependencies.ShouldNotContain(roslyn);
            }
        }
    }

    private static string InspectPackage(string package)
    {
        using var archive = ZipFile.OpenRead(package);
        archive.GetEntry($"build/{PackageId}.targets").ShouldNotBeNull();
        archive.GetEntry("build/ArchitectureChecks.cs.txt").ShouldNotBeNull();
        archive.GetEntry($"build/{PackageId}.props").ShouldBeNull();
        archive.GetEntry($"lib/net10.0/{PackageId}.dll").ShouldNotBeNull();
        archive.GetEntry("icon.png").ShouldNotBeNull();
        archive.GetEntry("README.md").ShouldNotBeNull();
        using var stream = archive.GetEntry($"{PackageId}.nuspec")!.Open();
        var metadata = XDocument.Load(stream);
        metadata.Descendants().Where(element => element.Name.LocalName == "dependency")
            .Select(element => element.Attribute("id")!.Value).ShouldBe(["TngTech.ArchUnitNET"]);
        return metadata.Descendants().Single(element => element.Name.LocalName == "version").Value;
    }

    private static string FindRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, Solution)))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException(PackageId);
    }
}
