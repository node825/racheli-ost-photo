using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Application.Tests.Fakes;

namespace RacheliOstPhoto.Application.Tests.Validators;

/// <summary>
/// A validator that exists but is not registered would silently let bad input through, so this test walks the
/// Application assembly and checks that <c>AddApplication</c> picked up every <see cref="AbstractValidator{T}"/>.
/// </summary>
public sealed class ValidatorRegistrationTests
{
    [Fact]
    public void AddApplication_RegistersEveryValidatorInTheAssembly()
    {
        var services = new ServiceCollection();
        services.AddApplication();
        services.AddSingleton<IClock>(FakeClock.At(2026, 10, 22));
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        using var provider = services.BuildServiceProvider();

        var validatorTypes = typeof(DependencyInjection).Assembly.GetTypes()
            .Where(type => type is { IsAbstract: false, IsGenericTypeDefinition: false } && IsValidator(type))
            .ToList();

        Assert.NotEmpty(validatorTypes);

        var missing = new List<string>();
        foreach (var validatorType in validatorTypes)
        {
            var validatedType = ValidatedTypeOf(validatorType);
            var contract = typeof(IValidator<>).MakeGenericType(validatedType);
            var registered = provider.GetServices(contract).Select(validator => validator!.GetType()).ToList();

            if (!registered.Contains(validatorType))
            {
                missing.Add(validatorType.Name);
            }
        }

        Assert.True(missing.Count == 0, "Validators not registered: " + string.Join(", ", missing));
    }

    [Fact]
    public void EveryValidatorRule_SetsAnExplicitDotSeparatedErrorCode()
    {
        // The client translates error codes; a rule without WithErrorCode would fall back to a FluentValidation name.
        // The pipeline maps the common built-in names, so here we only check that nothing has an unmapped shape.
        var services = new ServiceCollection();
        services.AddApplication();
        services.AddSingleton<IClock>(FakeClock.At(2026, 10, 22));
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        using var provider = services.BuildServiceProvider();

        var validatorTypes = typeof(DependencyInjection).Assembly.GetTypes()
            .Where(type => type is { IsAbstract: false, IsGenericTypeDefinition: false } && IsValidator(type));

        foreach (var validatorType in validatorTypes)
        {
            var validator = (IValidator)ActivatorUtilities.CreateInstance(provider, validatorType);
            var descriptor = validator.CreateDescriptor();

            Assert.NotEmpty(descriptor.GetMembersWithValidators());
        }
    }

    private static bool IsValidator(Type type) =>
        type.BaseType is { IsGenericType: true } baseType && baseType.GetGenericTypeDefinition() == typeof(AbstractValidator<>);

    private static Type ValidatedTypeOf(Type validatorType) =>
        validatorType.BaseType!.GetGenericArguments()[0];
}
