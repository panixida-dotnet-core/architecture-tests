# PANiXiDA.Core.ArchitectureTests

Run reusable architecture checks alongside your application tests with `dotnet test`. Seven NuGet packages target .NET 10 and xUnit v3.

| Package | Scope |
| --- | --- |
| `PANiXiDA.Core.ArchitectureTests` | 15 checks for module structure and dependencies. No EF Core or database provider dependency. |
| `PANiXiDA.Core.ArchitectureTests.Application` | Two cases checking child validators for pagination and sorting on queries. |
| `PANiXiDA.Core.ArchitectureTests.Domain` | Three checks for identifier ownership and unit test files that mirror domain types and methods. |
| `PANiXiDA.Core.ArchitectureTests.Presentation.Http` | Five checks for aggregate endpoint groups, mapping uniqueness, repeated group authorization and HTTP setup in Host. |
| `PANiXiDA.Core.ArchitectureTests.TestConventions` | Six source checks for unit, integration and functional tests in application modules. |
| `PANiXiDA.Core.ArchitectureTests.DependencyInjection` | One runtime check for module registrations without any EF Core dependency. |
| `PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore` | Six checks including nonempty default sorting for applications using `PANiXiDA.Core.Infrastructure.Persistence.Ef`. |

## Status

[![CI](https://github.com/panixida-dotnet-core/architecture-tests/actions/workflows/ci.yml/badge.svg)](https://github.com/panixida-dotnet-core/architecture-tests/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/v/PANiXiDA.Core.ArchitectureTests.svg)](https://www.nuget.org/packages/PANiXiDA.Core.ArchitectureTests)
[![NuGet downloads](https://img.shields.io/nuget/dt/PANiXiDA.Core.ArchitectureTests.svg)](https://www.nuget.org/packages/PANiXiDA.Core.ArchitectureTests)
[![Target Framework](https://img.shields.io/badge/target-net10.0-512BD4)](https://dotnet.microsoft.com/)
[![License](https://img.shields.io/badge/license-Apache--2.0-blue.svg)](LICENSE)

## Requirements

- .NET 10 SDK and a C# test project targeting `net10.0` with a direct reference to `xunit.v3`.
- Production projects under `src/` with unique project names that match their assembly names.
- The source tree and compiled assemblies available when the tests run.

## Installation

Reference the base package in **one** test project. `PrivateAssets="all"` keeps the dependency local to that project. Use a version available from your NuGet feed.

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

### Application

Add `<PackageReference Include="PANiXiDA.Core.ArchitectureTests.Application" PrivateAssets="all" />` to the same test project. The extension discovers queries through the test project's dependency manifest. Each matching property must use the expected child validator in every query validator. Discovery includes abstract query types and derived query interfaces. Validators need public parameterless constructors. Queries without pagination or sorting parameters require no setup.

### Domain

For a test project that already references the production modules, add the extension alongside the base package. With Central Package Management, pin all installed architecture packages to the same release in `Directory.Packages.props`.

```xml
<PackageReference Include="PANiXiDA.Core.ArchitectureTests.Domain" PrivateAssets="all" />
```

The extension resolves Core.Domain markers from the application's runtime assemblies. It brings in Roslyn for source parsing and has no dependency on EF Core or a specific Core.Domain package version. Keep the existing references that supply the Domain assemblies and their runtime dependencies.

The ownership check scans every production Domain assembly, including those in incomplete modules. A concrete entity derived from `Entity<TId>` owns that exact identifier type. Otherwise `CustomerId` needs an entity named `Customer` in another Domain assembly. The check accepts modules without identifiers.

The two source checks use complete modules from the selected profile. A type named `Shop.Sales.Domain.Orders.Order` maps to `tests/Modules/Sales/Shop.Sales.UnitTests/Domain/Orders/OrderTests.cs`. The extension reads physical C# sources, including uncompiled files, and skips `bin` and `obj`.

A missing file fails the file check. In existing files, each Fact or Theory method counts once. Two overloads of `Pay` require at least two test method names starting with `Pay_Should_` in the matching file. These counts do not establish whether the tests execute each overload.

### HTTP presentation

For applications that expose aggregate roots through HTTP endpoint groups, add the optional package directly to the same xUnit v3 project.

```xml
<PackageReference Include="PANiXiDA.Core.ArchitectureTests.Presentation.Http" PrivateAssets="all" />
```

The extension loads the application's Domain and Presentation assemblies for complete modules. For `Shop.Sales.Domain.Orders.Order`, it expects exactly one concrete `IEndpointGroup` with the full name `Shop.Sales.Presentation.Features.Orders.OrdersEndpoints`. It pluralizes singular aggregate names with Humanizer and reads compiled type names independently of source paths. Applications without this HTTP convention can omit the package. Functional test file checks remain in `.TestConventions`.

The mapping and HTTP setup checks share a Roslyn snapshot of the root solution (`.slnx` or `.sln`). Restore and build the solution before running them. Mapping checks inspect compiled source documents in `.Presentation` projects under `src/`, excluding `bin`, `obj`, `Generated` and `Migrations`. Each concrete endpoint declared in these documents needs a mapping. Endpoint and group types need parameterless constructors so their metadata can be read without starting a web host.

Calls to Core HTTP `AddHttp` and `UseHttp` belong in Host. The setup check resolves method symbols in all compiled production documents, including linked files, so unrelated methods with these names are allowed.

An endpoint name is unique across the application, including all API versions. Names are case-sensitive. A constant `WithName` on a mapping statement overrides the endpoint's `Name`. Route keys compare the group API version, each HTTP method and the combined group and endpoint path without regard to case. Empty path segments are ignored. For `MapMethods`, the check uses the distinct constant strings in the methods argument.

The workspace evaluates the solution's default configuration. Use the same configuration for the test build when source items vary by configuration. Keep mappings in concrete, top-level endpoints. The declared C# type name must match the compiled endpoint's full name. An unresolved mapping fails discovery. An expression-bodied method or a local variable initializer falls back to the endpoint's `Name` property.

When the MSBuild workspace package is transitive, the HTTP build target supplies its .NET build host from the resolved NuGet package. A direct workspace reference already supplies that content.

The authorization check compares the normalized argument expressions on the mapping statement and its group using ordinal equality. Identical dynamic calls count as repetitions. The check never executes policy expressions.

### Test conventions

Add the following direct reference to check the test files for handlers, validators, Infrastructure implementations and endpoints. The runner needs the module assemblies and their runtime dependencies, including Presentation. The extension shares the Domain package's source reader. Only direct package references generate test classes.

```xml
<PackageReference Include="PANiXiDA.Core.ArchitectureTests.TestConventions" PrivateAssets="all" />
```

For example, `Shop.Sales.Application.Orders.PlaceHandler` maps to `tests/Modules/Sales/Shop.Sales.UnitTests/Application/Orders/PlaceHandlerTests.cs`. Application unit files need a Fact or Theory. Infrastructure and Presentation mirror their namespaces under `.IntegrationTests/Infrastructure` and `.FunctionalTests/Presentation`. These file checks only require the expected paths to exist.

The method checks count names in existing files against the contract, including inherited overloads. Integration tests follow the original signature convention with unqualified Fact or Theory attributes on public void, Task or ValueTask methods. No test methods are executed by these checks.

### Dependency injection

Add this reference to check the final service descriptors for implementations of the module's own Domain and Application interfaces. The check accepts registrations by implementation type or instance and never invokes service factories.

```xml
<PackageReference Include="PANiXiDA.Core.ArchitectureTests.DependencyInjection" PrivateAssets="all" />
```

Both the registration and integration checks use the module's declared interfaces and `IsAssignableFrom`. A class implementing only `IStore<Order>` does not match an open `IStore<>` definition. A local non-generic interface derived from a closed generic contract is included, along with its inherited methods.

The generated `DependencyInjectionChecks` class accepts a partial `Configure(DependencyInjectionOptions options)` method. Both runtime extensions use the same registration convention. They create separate service collections, so apply any required settings to both. You can share a configuration method taking `DependencyInjectionOptions` because `EntityFrameworkOptions` derives from it.

### Entity Framework Core

For applications using Core EF persistence, add the extension to the same test project. Pin all architecture packages to the same release in `Directory.Packages.props`. The two direct references below register 21 cases. Add the other five extensions for 38 cases in total.

```xml
<ItemGroup>
  <PackageReference Include="PANiXiDA.Core.ArchitectureTests" PrivateAssets="all" />
  <PackageReference Include="PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore" PrivateAssets="all" />
  <ProjectReference Include="../../src/**/*.csproj" />
</ItemGroup>
```

Keep existing project references when they already supply each module's Domain, Application and Infrastructure assemblies and their runtime dependencies. The wildcard is a single option for a test project under `tests/<project>/`. No module list or solution edit is required. The base package's fallback copies metadata inputs only. The extension needs a runnable project graph.

The extension uses the same root, profile and module prefixes as the base library. It invokes each module's public static `AddInfrastructure(IServiceCollection, IConfiguration, ...)` and resolves services within a fresh scope. Additional parameters receive their declared defaults or null. It reads EF's relational model without opening a connection, executing a query or applying migrations. Registration and context setup must also be safe to run offline.

Both extensions locate `appsettings.json` beside the discovered Host project. They use only key paths to supply offline placeholders for PostgreSQL entries under `ConnectionStrings` and `S3Storage:BucketName` at any depth. File values, environment variables, environment-specific files and user secrets are never added to the test configuration. If the file is absent, registration receives the existing in-memory settings. Use the partial `Configure` hook for other requirements. Explicit settings take precedence.

Each declared read model sorting must provide a public static `DefaultSorting` with at least one sorting field. No sorting type is required. Set `options.RequireDefaultSorting = false;` in `Configure(EntityFrameworkOptions options)` to allow `SortingParameters.None`.

For a different composition root, assign `options.CreateServices` a delegate receiving the infrastructure assembly and configuration. Return an `IServiceCollection` containing your scoped context factories and repositories. To change provider exclusions, set `options.IgnoreColumn` to a predicate taking the EF provider name and store column name. The default excludes PostgreSQL system columns only for the Npgsql provider.

For ASP.NET Identity, the extension matches the user and role arguments of the write context to the module’s `Write.DbModels` types. The same feature must have a static mapper from the aggregate to the model in `Write.Mappers`. The mapping must be unambiguous, declared for the exact entity in the same write context and present in its EF model.

For other write entities whose CLR names differ from the aggregate names, set `options.AlternateInlineEntityName` in the same method. For example, `options.AlternateInlineEntityName = aggregate => "Stored" + aggregate.Name;` also accepts `StoredOrder` for `Order`. The explicit override accepts simple CLR names. A dedicated configuration must target the aggregate type itself and belong in the exact `Persistence.Features.Orders.Write` namespace. The extension uses Roslyn to find inline `Entity<T>` declarations in source files declaring a write context. The actual write model must also include a matching entity.

### Conventions

Projects in a module share a name prefix. For example, `Shop.Sales.Domain` and `Shop.Sales.Application` belong to `Shop.Sales`. Any layer required by the selected profile can identify a module.

For a `Sales` module with an `Order` aggregate, the extension expects `SalesReadDbContext` in `Infrastructure.Persistence.Core`, `IOrdersReadRepository` in `Application.Orders.Abstractions`, and `OrdersReadRepository` plus `DbModels.OrderReadDbModel` under `Infrastructure.Persistence.Features.Orders.Read`. Feature names use English pluralization. Read contexts derive from `ReadDbContext<>`. Write context names end in `WriteDbContext`. The extension compares the mapped tables within each module using their schema, store names, provider CLR types and nullability.

Each top-level public interface whose name ends in `Api` in a module's Contracts assembly must have exactly one concrete class implementing it across all production layers. That class belongs in the same module's Presentation assembly. Modules can omit API contracts.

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
| `Modular` | Default, including repositories with `src/Modules/` | One Host and its sibling Common. One or more modules, each with Contracts, Domain, Application, Infrastructure, and Presentation. |
| `Template` | `src/Module/` exists and `src/Modules/` is absent | One Host and at least one module with Domain, Application, Infrastructure, and Presentation. |

Both profiles skip module isolation until there are two modules. Feature checks apply to the types present in the application. An empty module needs no sample aggregates, database contexts, handlers, validators, repositories or endpoints.

In `Modular`, each module needs a Host configuration. For `Shop.Orders`, the package checks both the compiled type `Shop.Host.Configurations.Modules.OrdersModuleConfiguration` and the file `src/Shop.Host/Configurations/Modules/OrdersModuleConfiguration.cs`.

In `Template`, xUnit skips the five Contracts checks, the two Common checks, and the Host configuration check. A missing required layer fails the completeness check. For example, deleting `Shop.Orders.Contracts` from a `Modular` application leaves the profile unchanged.

### Build integration

NuGet imports `build/PANiXiDA.Core.ArchitectureTests.targets`. The target generates one test class under `obj/` during compilation and skips design-time builds. Keep SDK assembly info generation enabled so the test assembly receives the discovery settings.

The target reuses assemblies copied by ordinary project references. It restores and builds unreferenced projects and those referenced with `Private="false"` or `ReferenceOutputAssembly="false"`, then copies their assemblies into the test output. For this step, place `Directory.Build.props` at the repository root, use `tests/<project>/`, or set `ArchitectureTestsRoot` explicitly.

The base checks inspect Host through metadata. The EF extension uses its own target to generate `EntityFrameworkChecks` and loads the referenced module assemblies at runtime.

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

Nerdbank.GitVersioning tracks all seven libraries through `version.json`. A solution pack produces seven NuGet packages with the same version. Each contains its library, build target, xUnit template, README and icon. Use `./out` as a local source and install the version recorded in the generated packages.

### Continuous integration

Every pull request and push to `main` runs formatting, tests, and SonarQube analysis. The shared workflow discovers test projects under `tests/`. Set the repository variable `COVERAGE_ASSEMBLY_FILTERS` to `+PANiXiDA.Core.ArchitectureTests;+PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore;+PANiXiDA.Core.ArchitectureTests.Domain;+PANiXiDA.Core.ArchitectureTests.TestConventions;+PANiXiDA.Core.ArchitectureTests.DependencyInjection;+PANiXiDA.Core.ArchitectureTests.Presentation.Http;+PANiXiDA.Core.ArchitectureTests.Application` to include all seven libraries in the coverage report.

Publishing from `main` requires successful formatting, tests and the SonarQube Quality Gate. The shared workflow packs the solution and pushes `./out/*.nupkg`. The publishing key must cover all package IDs. A partial release can leave one ID published. To recover, verify that any existing package is from the same release, then push only the missing artifacts or retry with the original artifacts and `dotnet nuget push "./out/*.nupkg" --source https://api.nuget.org/v3/index.json --skip-duplicate` using configured credentials. A plain rerun of the shared publish job can fail with HTTP 409. Never reuse a published version for changed content.

## Project Structure

```text
.
├── src/
│   ├── PANiXiDA.Core.ArchitectureTests/
│   ├── PANiXiDA.Core.ArchitectureTests.Domain/
│   ├── PANiXiDA.Core.ArchitectureTests.Presentation.Http/
│   ├── PANiXiDA.Core.ArchitectureTests.TestConventions/
│   ├── PANiXiDA.Core.ArchitectureTests.Application/
│   ├── PANiXiDA.Core.ArchitectureTests.DependencyInjection/
│   └── PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore/
├── tests/
│   ├── PANiXiDA.Core.ArchitectureTests.UnitTests/
│   ├── PANiXiDA.Core.ArchitectureTests.IntegrationTests/
│   ├── PANiXiDA.Core.ArchitectureTests.Domain.UnitTests/
│   ├── PANiXiDA.Core.ArchitectureTests.Domain.IntegrationTests/
│   ├── PANiXiDA.Core.ArchitectureTests.Presentation.Http.UnitTests/
│   ├── PANiXiDA.Core.ArchitectureTests.Presentation.Http.IntegrationTests/
│   ├── PANiXiDA.Core.ArchitectureTests.TestConventions.UnitTests/
│   ├── PANiXiDA.Core.ArchitectureTests.TestConventions.IntegrationTests/
│   ├── PANiXiDA.Core.ArchitectureTests.Application.UnitTests/
│   ├── PANiXiDA.Core.ArchitectureTests.DependencyInjection.UnitTests/
│   ├── PANiXiDA.Core.ArchitectureTests.Application.IntegrationTests/
│   ├── PANiXiDA.Core.ArchitectureTests.DependencyInjection.IntegrationTests/
│   ├── PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.UnitTests/
│   └── PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.IntegrationTests/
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
