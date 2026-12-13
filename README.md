# PANiXiDA.Core.ArchitectureTests

[![CI](https://github.com/panixida-dotnet-core/architecture-tests/actions/workflows/ci.yml/badge.svg)](https://github.com/panixida-dotnet-core/architecture-tests/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/v/PANiXiDA.Core.ArchitectureTests.svg)](https://www.nuget.org/packages/PANiXiDA.Core.ArchitectureTests)
[![Target Framework](https://img.shields.io/badge/target-net10.0-512BD4)](https://dotnet.microsoft.com/)
[![License](https://img.shields.io/github/license/panixida-dotnet-core/architecture-tests.svg)](LICENSE)

The package checks the structure and dependencies of modular .NET applications.
Each check appears as a separate xUnit test, with the offending project, type or path in the failure message.

## Installation

Add the package to **one existing C# .NET 10 test project** that directly references `xunit.v3`.
Use the version from your feed. For example, with Central Package Management and version overrides enabled, build a local package with `dotnet pack src/PANiXiDA.Core.ArchitectureTests -p:PackageVersion=1.0.0-local -o ./feed`, then use that feed during restore.

```xml
<ItemGroup>
  <PackageReference Include="PANiXiDA.Core.ArchitectureTests" VersionOverride="1.0.0-local" PrivateAssets="all" />
</ItemGroup>
```

Use `Version` instead of `VersionOverride` outside Central Package Management.
If the version is already managed centrally, omit both attributes.
The package uses the project's existing runner and references.
Run `dotnet test` from the test project or use `dotnet test --project path/to/Checks.csproj` from the repository root.
To select only these tests on Microsoft.Testing.Platform, add
`--filter-class PANiXiDA.Core.ArchitectureTests.Generated.ArchitectureChecks`.
Existing handwritten tests continue to run until you remove them separately.

## Discovery and configuration

The default search walks up from the test project to the nearest directory containing `src`.
A module is the shared prefix of its layer project names. Every recognized layer can identify a module.
Project filenames must match assembly names and be unique within the source tree.
A missing root, empty discovery, missing required project or missing DLL fails the suite.

| Profile | Selection | Requirements |
| --- | --- | --- |
| `Modular` | Default, including `src/Modules` | Contracts, Domain, Application, Infrastructure and Presentation per module. One Host and its sibling Common. At least two modules for isolation. |
| `Template` | `src/Module` exists and `src/Modules` does not | Domain, Application, Infrastructure and Presentation per module. One Host. A single module is supported. |

In `Template`, xUnit skips the four Contracts checks, two Common checks and the Host configuration check.
It also skips isolation when there is only one module. A missing required layer never selects a smaller profile.

For a different layout, set either property in the test project.
The repository root can be absolute or relative to the test project and must contain `src`.

```xml
<PropertyGroup>
  <ArchitectureTestsProfile>Modular</ArchitectureTestsProfile>
  <ArchitectureTestsRoot>../..</ArchitectureTestsRoot>
</PropertyGroup>
```

## Checks

Seven ArchUnitNET rules inspect compiled types. The suite checks the assembly identities behind reported violations
because different assemblies can contain generated types with identical names.
External abstractions remain available. Module isolation separately checks the compiled assembly references
between internal layers of different modules.

| Source | Forbidden type dependencies | Allowed direct project references in Modular |
| --- | --- | --- |
| Contracts | Internal module layers, Host, Common | None |
| Common | All module layers and Host | None |
| Domain | Contracts, Application, Infrastructure, Presentation, Host, Common | None |
| Application | Contracts, Infrastructure, Presentation, Host | Own Domain and Common |
| Infrastructure | Presentation and Host | Own Domain and Application, any Contracts, Common |
| Presentation | Domain, Infrastructure and Host | Own Application, any Contracts, Common |

The Contracts consumer rule excludes Domain, Application and Common. Infrastructure, Presentation,
Host and Contracts itself can use Contracts types. The direct reference check permits only Infrastructure,
Presentation and Host to reference a Contracts project. Other Host references are unrestricted.

Four project checks read literal `ProjectReference Include` values directly from each production `.csproj`.
Each literal path in a semicolon-separated list is resolved relative to that file with either slash style,
then compared by project filename.
This includes unused and conditional declarations. Imports, properties, globs and transitive references
are not evaluated. Place test projects under `tests`; test suffixes and explicit `IsTestProject` markers
also exclude projects under `src`.

The remaining two checks require the declared layer assemblies and, for Modular, both
`<Host>.Configurations.Modules.<Module>ModuleConfiguration` and its source file under
`src/<Host>/Configurations/Modules/<Module>ModuleConfiguration.cs`.

## Build integration

NuGet imports `build/PANiXiDA.Core.ArchitectureTests.targets` for a direct reference.
It activates for C# test builds with a direct `xunit.v3` package reference, skips design-time builds,
and copies one generated class into the intermediate directory. The SDK emits discovery settings as assembly metadata.
Keep SDK assembly info generation enabled. The source tree and test binaries must be available when running tests.

The target uses the production assemblies copied by ordinary project references. It restores and builds
unreferenced projects and projects referenced with `ReferenceOutputAssembly="false"` or `Private="false"`,
then copies their assemblies into the test output for inspection.
The checks read metadata directly from the compiled files, so a host's runtime dependencies do not have to be
installed in the test project. The target does not edit project files or the solution. For this fallback, place `Directory.Build.props` at the repository
root, use `tests/<project>`, or specify `ArchitectureTestsRoot` explicitly.

## Development

```bash
dotnet restore
dotnet format --verify-no-changes --severity warn --no-restore
dotnet build -c Release --no-restore
dotnet test -c Release --no-build
dotnet pack src/PANiXiDA.Core.ArchitectureTests -c Release --no-build
```

Unit tests cover the dependency matrix and discovery. Integration tests compile temporary repositories
and install a real NuGet package. The shared `dotnet-tests.yml` workflow searches `tests/` by default.
Set the repository variable `COVERAGE_ASSEMBLY_FILTERS` to `+PANiXiDA.Core.ArchitectureTests` so the
organization's `-*Tests*` exclusion does not remove the package assembly from coverage.
The SonarQube Quality Gate is required before publication from `main`.

## License

[Apache-2.0](LICENSE)
