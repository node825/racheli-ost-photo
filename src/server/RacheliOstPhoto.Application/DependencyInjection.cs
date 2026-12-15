using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using RacheliOstPhoto.Application.Common.Behaviors;
using RacheliOstPhoto.Application.Common.Dispatcher;

namespace RacheliOstPhoto.Application;

/// <summary>Registers the dispatcher, the pipeline behaviors (in order) and every handler and validator in this assembly.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<ISender, Sender>();

        // Registration order is execution order: logging wraps validation, validation wraps the handler.
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        var assembly = typeof(DependencyInjection).Assembly;

        var handlerRegistrations =
            from type in assembly.GetTypes()
            where type is { IsAbstract: false, IsInterface: false, IsGenericTypeDefinition: false }
            from contract in type.GetInterfaces()
            where contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IRequestHandler<,>)
            select (Contract: contract, Implementation: type);

        foreach (var (contract, implementation) in handlerRegistrations)
        {
            services.AddScoped(contract, implementation);
        }

        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);

        return services;
    }
}
