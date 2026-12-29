using FluentValidation;
using FluentValidation.Validators;
using PANiXiDA.Core.Application.Querying.Pagination;
using PANiXiDA.Core.Application.Querying.Sorting;
using PANiXiDA.Core.ArchitectureTests.Application.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.Application.Validation;

internal static class QueryValidators
{
    private const string SortingSuffix = "SortingValidator";

    internal static IEnumerable<string> Violations(Type query, Type parameterType)
    {
        var properties = query.GetProperties().Where(property => property.PropertyType == parameterType).ToArray();
        if (properties.Length == 0)
        {
            yield break;
        }

        var expected = typeof(PaginationParametersValidator);
        if (parameterType == typeof(SortingParameters))
        {
            var models = QueryResults.ReadModels(query);
            if (models.Length != 1)
            {
                yield return $"{query.FullName}: sorting requires exactly one result read model.";
                yield break;
            }

            var name = models[0].FullName + SortingSuffix;
            var validator = models[0].Assembly.GetType(name);
            if (!typeof(SortingParametersValidator).IsAssignableFrom(validator))
            {
                yield return $"{query.FullName}: missing {name}.";
                yield break;
            }

            expected = validator!;
        }

        var contract = typeof(IValidator<>).MakeGenericType(query);
        var validators = query.Assembly.GetTypes().Where(type =>
            type is { IsClass: true, IsAbstract: false } && contract.IsAssignableFrom(type)).ToArray();
        if (validators.Length == 0)
        {
            yield return $"{query.FullName}: missing IValidator<{query.Name}>.";
        }

        foreach (var type in validators)
        {
            var descriptor = ((IValidator)Activator.CreateInstance(type)!).CreateDescriptor();
            foreach (var property in properties.Where(property => !HasChild(descriptor, property.Name, expected)))
            {
                yield return $"{type.FullName}: {property.Name} must use {expected.FullName}.";
            }
        }
    }

    private static bool HasChild(IValidatorDescriptor descriptor, string property, Type expected)
    {
        return descriptor.GetValidatorsForMember(property).Any(component =>
            component.Validator is IChildValidatorAdaptor adaptor && adaptor.ValidatorType == expected);
    }
}
