namespace RacheliOstPhoto.Application.Common.Dispatcher;

/// <summary>Handles exactly one request type. Registered by assembly scan in <see cref="DependencyInjection"/>.</summary>
public interface IRequestHandler<in TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    Task<TResponse> Handle(TRequest request, CancellationToken cancellationToken);
}
