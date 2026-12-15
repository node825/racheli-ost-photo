namespace RacheliOstPhoto.Application.Common.Dispatcher;

/// <summary>
/// Marker for a command or query. <typeparamref name="TResponse"/> is always <c>Result</c> or <c>Result&lt;T&gt;</c>,
/// so every handler reports expected failures the same way.
/// </summary>
/// <typeparam name="TResponse">The type the matching handler returns.</typeparam>
#pragma warning disable CA1040 // A marker interface is the point: it ties a request to its response type at compile time.
public interface IRequest<TResponse>
{
}
#pragma warning restore CA1040
