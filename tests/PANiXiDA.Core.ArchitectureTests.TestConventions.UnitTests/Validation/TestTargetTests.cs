using PANiXiDA.Core.ArchitectureTests.TestConventions.Validation;

namespace PANiXiDA.Core.ArchitectureTests.TestConventions.UnitTests.Validation;

public sealed class TestTargetTests
{
    [Fact(DisplayName = "Shared parent methods count once and every overload needs its own matching name")]
    public void MissingMethods_WithInheritedOverloads_ReportsTheShortage()
    {
        var target = new TestTarget(typeof(TestTargetTests), [typeof(IParent), typeof(IChild)], "OrderTests.cs",
            ["Save_Should_Work", "save_Should_Work", "Save_ShouldFail"]);

        target.MissingMethods().Single().ShouldContain("expected 2 test method(s) starting with 'Save_Should_', found 1");
        (target with { Names = ["Save_Should_First", "Save_Should_Second"] }).MissingMethods().ShouldBeEmpty();
        (target with { Names = null }).MissingMethods().ShouldBeEmpty();
    }

    [Fact(DisplayName = "A unit test with the wrong path casing cannot supply test names")]
    public void Unit_WithoutExactSourcePath_ReturnsEmptyNames()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var type = typeof(TestTargetTests);
            var missing = TestTarget.Unit(type, [], directory.FullName, []);
            missing.Names.ShouldBeNull();
            var path = Path.Combine(directory.FullName, missing.RelativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, "class Test { [Fact] void Check() { } }");

            TestTarget.Unit(type, [], directory.FullName, [path.ToUpperInvariant()]).Names.ShouldNotBeNull().ShouldBeEmpty();
        }
        finally
        {
            directory.Delete(true);
        }
    }

    private interface IParent
    {
        int Value { get; }

        void Save();
    }

    private interface IChild : IParent
    {
        void Save(int value);
    }
}
