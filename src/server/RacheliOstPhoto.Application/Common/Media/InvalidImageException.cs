namespace RacheliOstPhoto.Application.Common.Media;

/// <summary>
/// Thrown by <see cref="Interfaces.IImageProcessor"/> when the bytes cannot be decoded as an image. The processor
/// translates its imaging library's exceptions into this one, so the upload command can turn it into a validation
/// error without Application knowing which library Infrastructure chose.
/// </summary>
public sealed class InvalidImageException : Exception
{
    public InvalidImageException()
    {
    }

    public InvalidImageException(string message)
        : base(message)
    {
    }

    public InvalidImageException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
