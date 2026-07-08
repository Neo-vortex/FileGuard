namespace FileGuard.Core.Detectors;

/// <summary>
/// Microsoft Word Open XML document (.docx). Shares the ZIP magic bytes (PK\3\4) with every other
/// OOXML format, so the deep check requires the "word/document.xml" part to be present.
/// </summary>
public sealed class DocxSignatureDetector : OpenXmlSignatureDetectorBase
{
    public override string TypeName => "DOCX";

    public override IReadOnlyCollection<string> Extensions { get; } = new[] { ".docx" };

    public override string MimeType => "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

    protected override string RequiredEntryPath => "word/document.xml";
}
