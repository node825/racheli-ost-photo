namespace RacheliOstPhoto.Application.Common.Dispatcher;

/// <summary>The rest of the pipeline after the current behavior, ending in the handler.</summary>
public delegate Task<TResponse> PipelineNext<TResponse>();

/// <summary>
/// Cross-cutting step that wraps every handler: logging, validation, and whatever comes later.
/// Behaviors run in registration order; the first registered is the outermost.
/// </summary>
public interface IPipelineBehavior<in TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    Task<TResponse> Handle(TRequest request, PipelineNext<TResponse> next, CancellationToken cancellationToken);
}
