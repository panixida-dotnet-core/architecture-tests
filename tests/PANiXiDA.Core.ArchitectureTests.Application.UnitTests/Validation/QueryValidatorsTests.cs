using FluentValidation;
using PANiXiDA.Core.Application.Messaging.Mediator.Contracts;
using PANiXiDA.Core.Application.Querying;
using PANiXiDA.Core.Application.Querying.Pagination;
using PANiXiDA.Core.Application.Querying.Sorting;
using PANiXiDA.Core.ArchitectureTests.Application.Validation;
using PANiXiDA.Core.ResultPattern;

namespace PANiXiDA.Core.ArchitectureTests.Application.UnitTests.Validation;

public sealed class QueryValidatorsTests
{
    [Fact(DisplayName = "Every matching property needs the expected child validator")]
    public void Violations_WithTwoValidatorsAndTwoProperties_ReportsOnlyMissingChildren()
    {
        var errors = QueryValidators.Violations(typeof(TwoPages), typeof(PaginationParameters)).ToArray();

        errors.Length.ShouldBe(1);
        errors[0].ShouldContain("MissingPage: Next must use");
        errors[0].ShouldContain(nameof(PaginationParametersValidator));
    }

    [Fact(DisplayName = "A sorting validator for another read model fails even when the base type matches")]
    public void Violations_WithWrongSortingValidator_RequiresExactType()
    {
        var error = QueryValidators.Violations(typeof(Search), typeof(SortingParameters)).Single();

        error.ShouldContain("Incomplete: SortingParameters must use");
        error.ShouldContain(typeof(ItemSortingValidator).FullName!);
    }

    [Fact(DisplayName = "A parameterized query requires a validator and a single result model with a valid sorting validator")]
    public void Violations_WithMissingOrAmbiguousTypes_ReportsTheCause()
    {
        var pagination = typeof(PaginationParameters);
        var sorting = typeof(SortingParameters);

        QueryValidators.Violations(typeof(Missing), pagination).Single().ShouldContain("missing IValidator<Missing>");
        QueryValidators.Violations(typeof(Missing), sorting).Single().ShouldContain("MissingModelSortingValidator");
        QueryValidators.Violations(typeof(WrongBase), sorting).Single().ShouldContain("OtherSortingValidator");
        QueryValidators.Violations(typeof(Ambiguous), sorting).Single().ShouldContain("exactly one result read model");
    }

    [Fact(DisplayName = "The descriptor convention requires a public parameterless validator constructor")]
    public void Violations_WithConstructorDependency_PreservesActivationError()
    {
        Should.Throw<MissingMethodException>(() =>
            QueryValidators.Violations(typeof(Injected), typeof(SortingParameters)).ToArray());
    }

    private sealed record Injected(SortingParameters SortingParameters) : IQuery<Result<Item>>;

    private sealed class InjectedValidator : AbstractValidator<Injected>
    {
        public InjectedValidator(ItemSortingValidator validator)
        {
            RuleFor(query => query.SortingParameters).SetValidator(validator);
        }
    }

    private sealed record Item : IReadModel;
    private sealed record MissingModel : IReadModel;
    private sealed record Other : IReadModel;
    private sealed class OtherSortingValidator;
    private sealed class ItemSortingValidator() : SortingParametersValidator(new HashSet<string>());
    private sealed class UnrelatedSortingValidator() : SortingParametersValidator(new HashSet<string>());
    private sealed record TwoPages(PaginationParameters First, PaginationParameters Next);
    private sealed record Search(SortingParameters SortingParameters) : IQuery<Result<Item>>;
    private sealed record Missing(PaginationParameters PaginationParameters, SortingParameters SortingParameters)
        : IQuery<Result<PaginationResult<MissingModel>>>;
    private sealed record WrongBase(SortingParameters SortingParameters) : IQuery<Result<Other>>;
    private sealed record Ambiguous(SortingParameters SortingParameters) : IQuery<Result<Item>>, IQuery<Result<Other>>;

    private sealed class MissingPage : AbstractValidator<TwoPages>
    {
        public MissingPage()
        {
            RuleFor(query => query.First).SetValidator(new PaginationParametersValidator());
            RuleFor(query => query.Next).NotNull();
        }
    }

    private sealed class Complete : AbstractValidator<Search>
    {
        public Complete()
        {
            RuleFor(query => query.SortingParameters).SetValidator(new ItemSortingValidator());
        }
    }

    private sealed class Incomplete : AbstractValidator<Search>
    {
        public Incomplete()
        {
            RuleFor(query => query.SortingParameters).SetValidator(new UnrelatedSortingValidator());
        }
    }
}
