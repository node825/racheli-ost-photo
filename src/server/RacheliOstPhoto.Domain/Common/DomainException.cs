namespace RacheliOstPhoto.Domain.Common;

/// <summary>
/// Thrown when an entity is used in a way the calling code should have prevented: a bug, not a business outcome.
/// Expected outcomes (a photo in an inactive category, an illegal status change) are returned as
/// <see cref="Result"/> failures instead.
/// </summary>
public sealed class DomainException : Exception
{
    public DomainException()
    {
    }

    public DomainException(string message)
        : base(message)
    {
    }

    public DomainException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
