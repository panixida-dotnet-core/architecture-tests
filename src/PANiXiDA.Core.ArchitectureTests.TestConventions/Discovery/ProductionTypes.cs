using System.Reflection;

namespace PANiXiDA.Core.ArchitectureTests.TestConventions.Discovery;

internal static class ProductionTypes
{
    private const string Application = "PANiXiDA.Core.Application";
    private const string Presentation = "PANiXiDA.Core.Presentation.Http";
    private const string Validation = "FluentValidation";
    private const string Command = Application + ".Messaging.Mediator.Handlers.ICommandHandler`2";
    private const string Query = Application + ".Messaging.Mediator.Handlers.IQueryHandler`2";
    private const string Event = Application + ".Messaging.EventBus.Handlers.IEventHandler`1";
    private const string Validator = Validation + ".IValidator`1";
    private const string Sorting = Application + ".Querying.Sorting.SortingParametersValidator";
    private const string Endpoint = Presentation + ".Endpoints.IEndpoint";

    internal static Type[] Handlers(Type type)
    {
        return [.. type.GetInterfaces().Where(contract => contract.IsGenericType)
            .Where(contract => IsHandler(contract.GetGenericTypeDefinition()))];
    }

    internal static bool IsValidator(Type type)
    {
        return type.GetInterfaces().Any(contract => contract.IsGenericType
                && Matches(contract.GetGenericTypeDefinition(), Validator, Validation))
            && !IsSortingValidator(type);
    }

    private static bool IsSortingValidator(Type type)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (Matches(current, Sorting, Application))
            {
                return true;
            }
        }

        return false;
    }

    internal static IEnumerable<Type> ApplicationClasses(Assembly assembly)
    {
        return assembly.GetTypes().Where(type => type is { IsClass: true, IsAbstract: false, Namespace: not null });
    }

    internal static IEnumerable<Type> Endpoints(Assembly assembly)
    {
        return assembly.GetTypes().Where(type => type is { IsClass: true, IsAbstract: false }
            && type.GetInterfaces().Any(contract => Matches(contract, Endpoint, Presentation)));
    }

    private static bool IsHandler(Type definition)
    {
        return definition.FullName is Command or Query or Event && definition == Type.GetType($"{definition.FullName}, {Application}");
    }

    private static bool Matches(Type type, string name, string assembly)
    {
        return type.FullName == name && type == Type.GetType($"{name}, {assembly}");
    }
}
