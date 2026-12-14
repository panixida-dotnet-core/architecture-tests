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

    [Fact(DisplayName = "An existing file outside the source set supplies no test names")]
    public void Read_WithExcludedPath_TreatsFileAsEmpty()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(root.FullName, UnitTestPath.For(typeof(Example)));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, "class Sample { [Fact] void Load_Should_Work() { } }");

            var test = DomainTest.Read(typeof(Example), root.FullName, []);

            test.TestNames.ShouldNotBeNull().ShouldBeEmpty();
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
