using System.Reflection;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Discovery;

internal sealed record IdentityMapping(Type Context, Type Entity)
{
    private const string IdentityAssembly = "Microsoft.AspNetCore.Identity.EntityFrameworkCore";
    private const string ContextDefinition = IdentityAssembly + ".IdentityDbContext`9, " + IdentityAssembly;
    private const string Models = "DbModels";
    private const string Mappers = "Mappers";
    private const int UserAndRole = 2;
    private const BindingFlags MappingMethods = BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly;

    private static readonly Type? IdentityContext = Type.GetType(ContextDefinition);

    internal static IdentityMapping? Find(PersistenceModule module, Type aggregate, string writeRoot, IEnumerable<Type> contexts)
    {
        var candidates = contexts.SelectMany(Entities)
            .Where(mapping => mapping.Entity.Assembly == module.Infrastructure
                && mapping.Entity.Namespace == $"{writeRoot}.{Models}")
            .ToArray();
        if (candidates.Length != 1)
        {
            return null;
        }

        var mapping = candidates[0];
        var mapped = module.Infrastructure.GetTypes()
            .Where(type => type.Namespace == $"{writeRoot}.{Mappers}")
            .SelectMany(type => type.GetMethods(MappingMethods))
            .Any(method => method.ReturnType == mapping.Entity
                && method.GetParameters().Any(parameter => parameter.ParameterType == aggregate));
        return mapped ? mapping : null;
    }

    private static IEnumerable<IdentityMapping> Entities(Type context)
    {
        for (var type = context.BaseType; type is not null; type = type.BaseType)
        {
            if (type.IsGenericType && type.GetGenericTypeDefinition() == IdentityContext)
            {
                return type.GetGenericArguments().Take(UserAndRole).Select(entity => new IdentityMapping(context, entity));
            }
        }

        return [];
    }
}
