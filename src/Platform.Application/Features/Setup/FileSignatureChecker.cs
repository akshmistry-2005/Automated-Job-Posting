using Platform.Domain.Enums;

namespace Platform.Application.Features.Setup;

public static class FileSignatureChecker
{
    private static readonly byte[] PdfMagic = "%PDF-"u8.ToArray();
    private static readonly byte[] PngMagic = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] JpegMagic = [0xFF, 0xD8, 0xFF];

    public static bool IsValidSignature(
        FilePurpose purpose,
        string fileName,
        string contentType,
        ReadOnlySpan<byte> headerBytes)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        var mime = contentType.Trim().ToLowerInvariant();

        return purpose switch
        {
            FilePurpose.RESUME or FilePurpose.COVER_LETTER => IsPdf(ext, mime, headerBytes),
            FilePurpose.LOGO => IsPng(ext, mime, headerBytes) || IsJpeg(ext, mime, headerBytes),
            FilePurpose.ONBOARDING_DOC => IsPdf(ext, mime, headerBytes) || IsPng(ext, mime, headerBytes) || IsJpeg(ext, mime, headerBytes),
            _ => false
        };
    }

    private static bool IsPdf(string ext, string mime, ReadOnlySpan<byte> headerBytes) =>
        ext == ".pdf"
        && mime is "application/pdf" or "application/x-pdf"
        && headerBytes.Length >= PdfMagic.Length
        && headerBytes[..PdfMagic.Length].SequenceEqual(PdfMagic);

    private static bool IsPng(string ext, string mime, ReadOnlySpan<byte> headerBytes) =>
        ext == ".png"
        && mime == "image/png"
        && headerBytes.Length >= PngMagic.Length
        && headerBytes[..PngMagic.Length].SequenceEqual(PngMagic);

    private static bool IsJpeg(string ext, string mime, ReadOnlySpan<byte> headerBytes) =>
        ext is ".jpg" or ".jpeg"
        && mime is "image/jpeg" or "image/pjpeg"
        && headerBytes.Length >= JpegMagic.Length
        && headerBytes[..JpegMagic.Length].SequenceEqual(JpegMagic);
}
