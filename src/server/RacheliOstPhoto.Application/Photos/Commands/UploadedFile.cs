namespace RacheliOstPhoto.Application.Photos.Commands;

/// <summary>
/// One file of an upload request, described without any HTTP type so the command stays framework-free.
/// The endpoint maps each <c>IFormFile</c> onto this record. <see cref="OpenRead"/> must return a fresh stream
/// positioned at the start every time it is called; the handler opens the file twice, once for the signature
/// check and once for processing, and disposes each stream itself.
/// </summary>
public sealed record UploadedFile(string FileName, string ContentType, long Length, Func<Stream> OpenRead);
