using PANiXiDA.Core.ArchitectureTests.Presentation.Http.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.Presentation.Http.UnitTests.Discovery;

public sealed class PresentationModuleTests
{
    [Fact(DisplayName = "Only concrete classes assignable to the actual marker participate")]
    public void ConcreteTypes_WithAbstractAndUnrelatedTypes_ReturnsConcreteImplementations()
    {
        Type[] types = [typeof(IMarker), typeof(Base), typeof(Item), typeof(string)];

        PresentationModule.ConcreteTypes(types, typeof(IMarker)).ShouldBe([typeof(Item)]);
        PresentationModule.ConcreteTypes(types, null).ShouldBeEmpty();
    }

    private interface IMarker;

    private abstract class Base : IMarker;

    private sealed class Item : Base;
}
