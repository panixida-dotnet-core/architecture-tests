namespace PANiXiDA.Core.ArchitectureTests.Domain.IntegrationTests.Fixtures;

internal sealed class DomainRepository : IDisposable
{
    private const string Module = DomainAssemblies.Module;
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory();

    internal DomainRepository()
    {
        _ = DomainAssemblies.Domain;
        var source = _root.CreateSubdirectory("src");
        foreach (var layer in new[] { "Contracts", "Domain", "Application", "Infrastructure", "Presentation" })
        {
            File.WriteAllText(Path.Combine(source.FullName, $"{Module}.{layer}.csproj"), "<Project />");
        }

        File.WriteAllText(Path.Combine(source.FullName, "Store.Incomplete.Application.csproj"), "<Project />");
        Tests = _root.CreateSubdirectory("tests").FullName;
        Directory.CreateDirectory(Path.Combine(Domain, "Orders", "States"));
        foreach (var name in new[] { "Line", "InvoiceId", "Amount", "Orders/States/Status" })
        {
            File.WriteAllText(Path.Combine(Domain, name + "Tests.cs"), "class Example { [Fact] void Check() { } }");
        }

        File.WriteAllText(Invoice, """
            class InvoiceTests
            {
                [Xunit.FactAttribute] void Pay_Should_First() { }
                [Theory, InlineData(1), InlineData(2)] void Pay_Should_Second(int amount) { }
            }
            """);
    }

    internal string Tests { get; }

    internal string Domain => Path.Combine(Tests, "Modules", "Sales", Module + ".UnitTests", "Domain");

    internal string Invoice => Path.Combine(Domain, "InvoiceTests.cs");

    internal void AddDomain(string source)
    {
        var name = $"Store.Module{Guid.NewGuid():N}";
        DomainAssemblies.CompileDomain(name, source);
        File.WriteAllText(Path.Combine(_root.FullName, "src", name + ".Domain.csproj"), "<Project />");
    }

    internal void RemoveLayer(string layer)
    {
        File.Delete(Path.Combine(_root.FullName, "src", $"{Module}.{layer}.csproj"));
    }

    public void Dispose()
    {
        _root.Delete(true);
    }
}
