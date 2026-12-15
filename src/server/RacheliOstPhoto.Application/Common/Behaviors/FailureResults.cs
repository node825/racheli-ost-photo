using System.Collections.Concurrent;
using System.Reflection;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Application.Common.Behaviors;

/// <summary>
/// Builds a failed <c>Result</c> or <c>Result&lt;T&gt;</c> for a response type that is only known as a generic
/// parameter. Behaviors need this to short-circuit the pipeline without knowing the handler's value type.
/// </summary>
internal static class FailureResults
{
    private static readonly MethodInfo GenericFailure = typeof(Result)
        .GetMethods(BindingFlags.Public | BindingFlags.Static)
        .Single(method => method.Name == nameof(Result.Failure) && method.IsGenericMethodDefinition);

    private static readonly ConcurrentDictionary<Type, Func<Error, object>> Factories = new();

    public static TResponse Create<TResponse>(Error error)
    {
        var factory = Factories.GetOrAdd(typeof(TResponse), static responseType =>
        {
            if (responseType == typeof(Result))
            {
                return failure => Result.Failure(failure);
            }

            if (responseType.IsGenericType && responseType.GetGenericTypeDefinition() == typeof(Result<>))
            {
                var method = GenericFailure.MakeGenericMethod(responseType.GetGenericArguments()[0]);
                return failure => method.Invoke(null, [failure])!;
            }

            throw new InvalidOperationException(
                $"{responseType.Name} is not a Result type. Every request must return Result or Result<T>.");
        });

        return (TResponse)factory(error);
    }
}
