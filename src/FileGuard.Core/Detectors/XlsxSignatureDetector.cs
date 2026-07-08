namespace FileGuard.Core.Detectors;

/// <summary>
/// Microsoft Excel Open XML workbook (.xlsx). Shares the ZIP magic bytes (PK\3\4) with every other
/// OOXML format, so the deep check requires the "xl/workbook.xml" part to be present.
/// </summary>
public sealed class XlsxSignatureDetector : OpenXmlSignatureDetectorBase
{
    public override string TypeName => "XLSX";

    public override IReadOnlyCollection<string> Extensions { get; } = new[] { ".xlsx" };

    public override string MimeType => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    protected override string RequiredEntryPath => "xl/workbook.xml";
}
