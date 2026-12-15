namespace RacheliOstPhoto.Application.Common.Dispatcher;

/// <summary>The single entry point endpoints use: build a request, send it, map the result.</summary>
public interface ISender
{
    Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken);
}
