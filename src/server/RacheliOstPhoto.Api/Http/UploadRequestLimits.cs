using RacheliOstPhoto.Application.Common.Media;

namespace RacheliOstPhoto.Api.Http;

/// <summary>
/// How large an upload request may be on the wire. The business limits (20 MB per file, 10 files per request) live
/// in <see cref="ImageSignatures"/> and are enforced by the upload command; the transport only has to let the largest
/// legal request through. Kestrel's default body limit (about 30 MB) and the multipart default (128 MB) are both too small.
/// </summary>
public static class UploadRequestLimits
{
    /// <summary>Room for the multipart boundaries, part headers and the categoryId field; 1 MB is far more than they need.</summary>
    public const long MultipartOverheadBytes = 1024 * 1024;

    /// <summary>Ten files of 20 MB plus the multipart framing: about 201 MB.</summary>
    public const long MaxRequestBodyBytes = ImageSignatures.MaxFilesPerUpload * ImageSignatures.MaxFileSizeBytes + MultipartOverheadBytes;
}
