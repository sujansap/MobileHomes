namespace MobileHomes.Application.Documents;

/// <summary>
/// The allowed file types, recognised by their first bytes ("magic numbers") rather
/// than by the file name or the content type the browser sends.
/// </summary>
public static class FileTypes
{
    public const string Pdf = "application/pdf";
    public const string Jpeg = "image/jpeg";
    public const string Png = "image/png";

    /// <summary>How many bytes <see cref="Detect"/> needs at most.</summary>
    public const int HeaderLength = 8;

    private static readonly (string ContentType, byte[] Signature)[] Signatures =
    [
        (Pdf, "%PDF-"u8.ToArray()),
        (Jpeg, [0xFF, 0xD8, 0xFF]),
        (Png, [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]),
    ];

    /// <summary>Returns the content type for the file's first bytes, or null when it is not allowed.</summary>
    public static string? Detect(ReadOnlySpan<byte> header)
    {
        foreach (var (contentType, signature) in Signatures)
        {
            if (header.StartsWith(signature))
            {
                return contentType;
            }
        }

        return null;
    }
}
