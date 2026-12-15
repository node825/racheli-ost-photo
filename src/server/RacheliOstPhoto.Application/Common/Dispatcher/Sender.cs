using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;

namespace RacheliOstPhoto.Application.Common.Dispatcher;

/// <summary>
/// The in-house dispatcher. For a request of runtime type <c>TRequest</c> it resolves
/// <c>IRequestHandler&lt;TRequest, TResponse&gt;</c> from the container, wraps it in every registered
/// <c>IPipelineBehavior&lt;TRequest, TResponse&gt;</c> (first registered = outermost) and runs the chain.
/// The generic plumbing lives in one small wrapper per request type, created once and cached.
/// </summary>
internal sealed class Sender(IServiceProvider serviceProvider) : ISender
{
    private static readonly ConcurrentDictionary<Type, object> Wrappers = new();

    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var wrapper = (RequestWrapper<TResponse>)Wrappers.GetOrAdd(
            request.GetType(),
            static (requestType, responseType) =>
                Activator.CreateInstance(typeof(RequestWrapper<,>).MakeGenericType(requestType, responseType))!,
            typeof(TResponse));

        return wrapper.Handle(request, serviceProvider, cancellationToken);
    }

    private abstract class RequestWrapper<TResponse>
    {
        public abstract Task<TResponse> Handle(IRequest<TResponse> request, IServiceProvider provider, CancellationToken cancellationToken);
    }

    private sealed class RequestWrapper<TRequest, TResponse> : RequestWrapper<TResponse>
        where TRequest : IRequest<TResponse>
    {
        public override Task<TResponse> Handle(IRequest<TResponse> request, IServiceProvider provider, CancellationToken cancellationToken)
        {
            var typedRequest = (TRequest)request;
            var handler = provider.GetRequiredService<IRequestHandler<TRequest, TResponse>>();

            PipelineNext<TResponse> pipeline = () => handler.Handle(typedRequest, cancellationToken);

            // Wrap from the innermost behavior outwards, so the first registered behavior runs first.
            foreach (var behavior in provider.GetServices<IPipelineBehavior<TRequest, TResponse>>().Reverse())
            {
                var next = pipeline;
                pipeline = () => behavior.Handle(typedRequest, next, cancellationToken);
            }

            return pipeline();
        }
    }
}
