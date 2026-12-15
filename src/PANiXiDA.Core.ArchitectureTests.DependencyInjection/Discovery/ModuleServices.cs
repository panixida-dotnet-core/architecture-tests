using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace PANiXiDA.Core.ArchitectureTests.DependencyInjection.Discovery;

internal static class ModuleServices
{
    private const string EntryPoint = "AddInfrastructure";
    private const BindingFlags RegistrationMethods = BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly;

    internal static IServiceCollection Create(Assembly infrastructure, IConfiguration configuration)
    {
        var method = infrastructure.GetTypes()
            .SelectMany(type => type.GetMethods(RegistrationMethods))
            .Single(IsRegistration);
        var services = new ServiceCollection();
        var arguments = method.GetParameters().Select(Argument).ToArray();
        method.Invoke(null, arguments);
        return services;

        object? Argument(ParameterInfo parameter)
        {
            if (parameter.ParameterType == typeof(IServiceCollection))
            {
                return services;
            }

            if (parameter.ParameterType == typeof(IConfiguration))
            {
                return configuration;
            }

            return parameter.HasDefaultValue ? parameter.DefaultValue : null;
        }
    }

    private static bool IsRegistration(MethodInfo method)
    {
        return method.Name == EntryPoint
            && method.GetParameters() is [var services, var configuration, ..]
            && services.ParameterType == typeof(IServiceCollection)
            && configuration.ParameterType == typeof(IConfiguration);
    }
}
