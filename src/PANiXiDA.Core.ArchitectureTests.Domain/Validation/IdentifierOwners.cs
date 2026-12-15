using PANiXiDA.Core.ArchitectureTests.Domain.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.Domain.Validation;

internal static class IdentifierOwners
{
    private const string IdentifierSuffix = "Id";

    internal static string[] Missing(Type[] types)
    {
        var owners = types.Select(type => (Type: type, Identifier: DomainTypes.OwnedIdentifier(type)))
            .Where(owner => owner.Identifier is not null)
            .ToArray();

        return [.. types.Where(DomainTypes.IsIdentifier)
            .Where(identifier => !owners.Any(owner => owner.Identifier == identifier
                || (owner.Type.Assembly != identifier.Assembly && owner.Type.Name + IdentifierSuffix == identifier.Name)))
            .Select(identifier => $"{identifier.FullName} must identify an aggregate root or entity in another Domain module.")
            .Order(StringComparer.Ordinal)];
    }
}
