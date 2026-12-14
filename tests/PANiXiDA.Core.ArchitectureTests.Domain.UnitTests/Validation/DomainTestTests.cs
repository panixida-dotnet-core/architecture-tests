using System.Runtime.CompilerServices;
using PANiXiDA.Core.ArchitectureTests.Domain.Discovery;
using PANiXiDA.Core.ArchitectureTests.Domain.Validation;

namespace PANiXiDA.Core.ArchitectureTests.Domain.UnitTests.Validation;

public sealed class DomainTestTests
{
    [Fact(DisplayName = "Only declared public, internal and protected internal methods count")]
    public void MissingMethods_WithMixedVisibility_RequiresAccessibleMethodsOnly()
    {
        var test = new DomainTest(typeof(Example), "ExampleTests.cs", ["Change_Should_Work", "Load_Should_Work", "Save_Should_Work"]);

        test.MissingMethods().ShouldBeEmpty();
    }

    [Fact(DisplayName = "A public test alone leaves internal static and protected internal instance methods untested")]
    public void MissingMethods_WithOnlyPublicMethodNamed_ReportsBothAccessibleNonPublicMethods()
    {
        var test = new DomainTest(typeof(Example), "ExampleTests.cs", ["Change_Should_Work"]);

        var violations = test.MissingMethods().ToArray();

        violations.Length.ShouldBe(2);
        violations.ShouldContain(message => message.Contains("Load_Should_", StringComparison.Ordinal));
        violations.ShouldContain(message => message.Contains("Save_Should_", StringComparison.Ordinal));
    }

    [Fact(DisplayName = "An overload group needs one matching test name per overload")]
    public void MissingMethods_WithInsufficientNames_ReportsCountAndPath()
    {
        var test = new DomainTest(typeof(Overloads), "OverloadsTests.cs",
            ["Run_Should_First", "run_Should_Second", "Run_ShouldFail", "TryRun_Should_Third"]);

        var violation = test.MissingMethods().Single();

        violation.ShouldContain("expected 2 test method(s) starting with 'Run_Should_', found 1 in 'OverloadsTests.cs'");
    }

    [Fact(DisplayName = "The method convention skips a file that does not exist")]
    public void MissingMethods_WithoutFile_SkipsType()
    {
        new DomainTest(typeof(Example), "ExampleTests.cs", null).MissingMethods().ShouldBeEmpty();
    }

    [Fact(DisplayName = "A physical file contributes names only when its exact path is in the source set")]
    public void Read_WithCaseSensitiveSourceSet_RequiresExactPath()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(root.FullName, UnitTestPath.For(typeof(Example)));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, "class Sample { [Fact] void Load_Should_Work() { } }");

            var paths = new HashSet<string>(StringComparer.Ordinal) { path.ToUpperInvariant() };

            var excluded = DomainTest.Read(typeof(Example), root.FullName, paths);
            paths.Add(path);
            var included = DomainTest.Read(typeof(Example), root.FullName, paths);

            excluded.TestNames.ShouldNotBeNull().ShouldBeEmpty();
            included.TestNames.ShouldNotBeNull().Single().ShouldBe("Load_Should_Work");
        }
        finally
        {
            root.Delete(true);
        }
    }

    private class Parent
    {
        public void Inherited() => throw new NotSupportedException();
    }

    private class Example : Parent
    {
        public int Value { get; set; }

        public void Change() => throw new NotSupportedException();

        internal static void Load() => throw new NotSupportedException();

        protected internal void Save() => throw new NotSupportedException();

        protected void Ignore() => throw new NotSupportedException();

        private protected void Hidden() => throw new NotSupportedException();

        private void Private() => throw new NotSupportedException();

        [CompilerGenerated]
        public void Generated() => throw new NotSupportedException();
    }

    private sealed class Overloads
    {
        public static void Run(int id) => throw new NotSupportedException();

        internal void Run() => throw new NotSupportedException();
    }
}
