using System.IO.Compression;
using FileGuard.Core.Abstractions;

namespace FileGuard.Core.Detectors;

/// <summary>
/// Shared logic for Office Open XML formats (DOCX, XLSX, PPTX, ...). All of them are plain ZIP
/// archives and therefore share the exact same magic bytes (50 4B 03 04, "PK\3\4"), so the header
/// check alone can never tell them apart. This base class opens the ZIP central directory and looks
/// for a "signature entry" that is unique to the concrete format (e.g. word/document.xml for DOCX).
/// This is exactly the extensibility point third-party packages should reuse for PPTX, ODT, etc.
/// </summary>
public abstract class OpenXmlSignatureDetectorBase : IFileSignatureDetector
{
    // Shared by every OOXML/ZIP based format.
    private static readonly byte[] ZipHeader = { 0x50, 0x4B, 0x03, 0x04 };

    public abstract string TypeName { get; }
    public abstract IReadOnlyCollection<string> Extensions { get; }
    public abstract string MimeType { get; }

    /// <summary>Path of a ZIP entry that must be present for this concrete OOXML format (e.g. "word/document.xml").</summary>
    protected abstract string RequiredEntryPath { get; }

    public int MinHeaderBytes => 4;

    public bool IsHeaderMatch(ReadOnlySpan<byte> header)
    {
        if (header.Length < ZipHeader.Length)
        {
            return false;
        }

        return header[..ZipHeader.Length].SequenceEqual(ZipHeader);
    }

    public bool ValidateContent(Stream seekableStream)
    {
        long originalPosition = seekableStream.Position;
        try
        {
            seekableStream.Position = 0;

            // leaveOpen: true because the guard/caller owns the stream lifetime, not this detector.
            using var archive = new ZipArchive(seekableStream, ZipArchiveMode.Read, leaveOpen: true);

            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                if (string.Equals(entry.FullName, RequiredEntryPath, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
        catch (InvalidDataException)
        {
            // Not actually a valid zip despite the matching header bytes.
            return false;
        }
        finally
        {
            seekableStream.Position = originalPosition;
        }
    }
}
