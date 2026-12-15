using PANiXiDA.Core.ArchitectureTests.Presentation.Http.Discovery;
using PANiXiDA.Core.ArchitectureTests.Presentation.Http.UnitTests.Features.People;
using PANiXiDA.Core.ArchitectureTests.Presentation.Http.Validation;

namespace PANiXiDA.Core.ArchitectureTests.Presentation.Http.UnitTests.Validation;

public sealed class EndpointGroupsTests
{
    private static readonly PresentationModule Module = new(typeof(EndpointGroupsTests).Assembly.GetName().Name!,
        [typeof(Person)], [typeof(PeopleEndpoints)]);

    [Fact(DisplayName = "Humanizer pluralizes an irregular singular in the namespace and type name")]
    public void Violations_WithIrregularPlural_MatchesFullName()
    {
        EndpointGroups.Violations(Module).ShouldBeEmpty();
    }

    [Fact(DisplayName = "A group in another Presentation module does not satisfy the expected fully qualified name")]
    public void Violations_WithWrongModule_ReportsExpectedGroup()
    {
        var module = Module with { AssemblyName = "Store.Other.Presentation" };

        EndpointGroups.Violations(module).Single().ShouldContain("Store.Other.Presentation.Features.People.PeopleEndpoints");
    }

    [Fact(DisplayName = "More than one matching entry fails the exact count check")]
    public void Violations_WithRepeatedGroup_ReportsDuplicates()
    {
        var module = Module with { Groups = [typeof(PeopleEndpoints), typeof(PeopleEndpoints)] };

        EndpointGroups.Violations(module).Single().ShouldContain("found 2");
    }

    private sealed class Person;
}
