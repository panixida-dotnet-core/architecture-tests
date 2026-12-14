# PANiXiDA.Core.ArchitectureTests

`PANiXiDA.Core.ArchitectureTests` is a NuGet package that checks layer dependencies and module boundaries in .NET applications.

The package adds 14 independent tests to an existing xUnit project. Run `dotnet test` to check the application without writing a test class, listing assemblies, or editing the solution.

## Status

[![CI](https://github.com/panixida-dotnet-core/architecture-tests/actions/workflows/ci.yml/badge.svg)](https://github.com/panixida-dotnet-core/architecture-tests/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/v/PANiXiDA.Core.ArchitectureTests.svg)](https://www.nuget.org/packages/PANiXiDA.Core.ArchitectureTests)
[![NuGet downloads](https://img.shields.io/nuget/dt/PANiXiDA.Core.ArchitectureTests.svg)](https://www.nuget.org/packages/PANiXiDA.Core.ArchitectureTests)
[![Target Framework](https://img.shields.io/badge/target-net10.0-512BD4)](https://dotnet.microsoft.com/)
[![License](https://img.shields.io/badge/license-Apache--2.0-blue.svg)](LICENSE)

## Features

- Detect forbidden type dependencies with ArchUnitNET.
- Catch direct project references even when no code uses them.
- Find missing layers and dependencies on another module's internal assemblies.
- Verify the configuration class and source file for each module in the Host project.

## Requirements

- .NET 10 SDK and a C# test project targeting `net10.0` with a direct reference to `xunit.v3`.
- Production projects under `src/` with unique project names that match their assembly names.
- The source tree and compiled assemblies available when the tests run.

## Installation

Reference the package in **one** test project. `PrivateAssets="all"` keeps the dependency local to that project. Use a version available from your NuGet feed.

```xml
<ItemGroup>
  <PackageReference Include="PANiXiDA.Core.ArchitectureTests" Version="1.0.*" PrivateAssets="all" />
</ItemGroup>
```

You can also install the package from the test project directory with the .NET CLI.

```bash
dotnet add package PANiXiDA.Core.ArchitectureTests
```

With Central Package Management, pin the version in `Directory.Packages.props` and omit `Version` in the test project.

```xml
<ItemGroup>
  <PackageReference Include="PANiXiDA.Core.ArchitectureTests" PrivateAssets="all" />
</ItemGroup>
```

## Architecture conventions

A module consists of projects that share a name prefix. For example, `Shop.Orders.Domain` and `Shop.Orders.Application` belong to `Shop.Orders`. Any layer required by the selected profile can identify a module.

Both profiles require the same four direct references in each module. The table shows the full `Modular` rules. “Own” means the target belongs to the same module. The `Template` profile does not require Contracts or Common projects.

| Layer | Required direct references | Optional direct references | Forbidden type dependencies |
| --- | --- | --- | --- |
| Contracts | None | None | Domain, Application, Infrastructure, Presentation, Host, Common |
| Common | None | None | All module layers and Host |
| Domain | None | None | Contracts, Application, Infrastructure, Presentation, Host, Common |
| Application | Own Domain | Common | Contracts, Infrastructure, Presentation, Host |
| Infrastructure | Own Domain and Application | Any Contracts, Common | Presentation and Host |
| Presentation | Own Application | Any Contracts, Common | Domain, Infrastructure and Host |

Only Infrastructure, Presentation, and Host can reference Contracts projects directly. Contracts can use their own types. Host can reference other layers freely.

ArchUnitNET checks compiled types. The package verifies assembly references before reporting a violation because generated types can share a name across assemblies. The isolation check also uses these references to detect dependencies on another module's internal layers.

To check required references, the suite runs `dotnet msbuild -getItem:ProjectReference` on each Application, Infrastructure, and Presentation project in the test build configuration. MSBuild evaluates the items without running build targets. For projects with multiple target frameworks, the check runs for each declared framework and names any framework missing a reference. The resolved path must match the module's own project. A transitive dependency, an inactive item, or a build-only reference with `ReferenceOutputAssembly="false"` cannot satisfy the rule.

The checks for forbidden references still read literal `ProjectReference Include` paths from production `.csproj` files, including unused and conditional references. Paths are relative to the declaring project. Both slash styles and semicolon-separated lists work. These checks do not expand imports, properties, globs, or transitive references.

## Basic Usage

Run the full suite from the test project directory. Existing handwritten tests run alongside the generated tests.

```bash
dotnet test
```

To run just the generated tests with Microsoft.Testing.Platform, use the class filter from the repository root. Replace the example path with your test project.

```bash
dotnet test --project tests/Shop.ArchitectureTests/Shop.ArchitectureTests.csproj \
  --filter-class PANiXiDA.Core.ArchitectureTests.Generated.ArchitectureChecks
```

For example, a direct reference from the Orders application layer to the Shipping infrastructure layer produces this failure.

```text
Shop.Orders.Application must not reference Shop.Shipping.Infrastructure.
```

## Configuration

The package discovers the repository and selects a profile automatically. You can override either setting in the test project.

```xml
<PropertyGroup>
  <ArchitectureTestsRoot>../..</ArchitectureTestsRoot>
  <ArchitectureTestsProfile>Modular</ArchitectureTestsProfile>
</PropertyGroup>
```

### Source directories

Discovery walks up from the test project to the nearest directory containing `src/`. `ArchitectureTestsRoot` accepts an absolute path or a path relative to the test project. Point it at the directory containing `src/`.

Keep test projects under `tests/`. Discovery skips `bin/`, `obj/`, recognized test project suffixes, and projects marked with `IsTestProject=true`. A missing `src/` directory, an empty module list, or a missing required project or assembly causes a test failure.

### Solution membership

When the repository root contains a solution, the completeness check uses `dotnet sln list` to verify each required module project by path. A project left on disk with a compiled DLL still fails if it was removed from the solution. Discovery prefers a single root `.slnx` and falls back to a root `.sln`. Multiple files of the selected format are ambiguous and fail the check. Repositories without a solution keep file and assembly discovery.

### Profiles

| Profile | Automatic selection | Required projects |
| --- | --- | --- |
| `Modular` | Default, including repositories with `src/Modules/` | One Host and its sibling Common. At least two modules for isolation, each with Contracts, Domain, Application, Infrastructure, and Presentation. |
| `Template` | `src/Module/` exists and `src/Modules/` is absent | One Host and at least one module with Domain, Application, Infrastructure, and Presentation. |

In `Modular`, each module needs a Host configuration. For `Shop.Orders`, the package checks both the compiled type `Shop.Host.Configurations.Modules.OrdersModuleConfiguration` and the file `src/Shop.Host/Configurations/Modules/OrdersModuleConfiguration.cs`.

In `Template`, xUnit skips the four Contracts checks, the two Common checks, and the Host configuration check. It also skips module isolation for a single module. A missing required layer fails the completeness check. For example, deleting `Shop.Orders.Contracts` from a `Modular` application leaves the profile unchanged.

### Build integration

NuGet imports `build/PANiXiDA.Core.ArchitectureTests.targets`. The target generates one test class under `obj/` during compilation and skips design-time builds. Keep SDK assembly info generation enabled so the test assembly receives the discovery settings.

The target reuses assemblies copied by ordinary project references. It restores and builds unreferenced projects and those referenced with `Private="false"` or `ReferenceOutputAssembly="false"`, then copies their assemblies into the test output. For this step, place `Directory.Build.props` at the repository root, use `tests/<project>/`, or set `ArchitectureTestsRoot` explicitly.

The checks read assembly metadata directly, so the test project can inspect Host without installing its runtime dependencies.

## Development

### Restore

```bash
dotnet restore
```

### Format

```bash
dotnet format
dotnet format --verify-no-changes --severity warn --no-restore
```

### Build

```bash
dotnet build --configuration Release
```

### Test

```bash
dotnet test --configuration Release
```

### Pack

```bash
dotnet pack --configuration Release --no-restore --output ./out
```

Nerdbank.GitVersioning tracks package inputs in `version.json`. The package includes the library, the MSBuild target, the xUnit test template, this README, and the package icon.

To try a local build, add `-p:PackageVersion=1.0.0-local` to the pack command and use `./out` as a NuGet source. Reference `1.0.0-local` in the test project. With Central Package Management, use `VersionOverride="1.0.0-local"` if overrides are enabled.

### Continuous integration

Every pull request and push to `main` runs formatting, tests, and SonarQube analysis. The shared workflow discovers test projects under `tests/`. Set the repository variable `COVERAGE_ASSEMBLY_FILTERS` to `+PANiXiDA.Core.ArchitectureTests` to include the library in the coverage report.

Publishing from `main` requires successful formatting, tests, and the SonarQube Quality Gate.

## Project Structure

```text
.
├── src/
│   └── PANiXiDA.Core.ArchitectureTests/
│       ├── build/
│       ├── Discovery/
│       ├── Profiles/
│       └── Validation/
├── tests/
│   ├── PANiXiDA.Core.ArchitectureTests.UnitTests/
│   └── PANiXiDA.Core.ArchitectureTests.IntegrationTests/
├── PANiXiDA.Core.ArchitectureTests.slnx
├── Directory.Build.props
├── Directory.Build.targets
├── Directory.Packages.props
├── global.json
├── version.json
├── icon.png
├── LICENSE
└── README.md
```

Unit tests cover project discovery and dependency rules. Integration tests compile sample repositories, install the local package, and verify that repeated builds register each check exactly once.

## License

This project is licensed under the Apache-2.0 license. See the [LICENSE](LICENSE) file for details.
