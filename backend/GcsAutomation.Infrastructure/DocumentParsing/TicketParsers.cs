namespace GcsAutomation.Infrastructure.DocumentParsing;

using System.Text;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Application.Tickets;

internal static class TicketFieldPatternExtractor
{
    private static readonly (string CanonicalField, string[] Labels)[] FieldMappings =
    [
        ("CustomerName", ["customer name", "client name", "account name"]),
        ("CustomerType", ["customer type", "service tier", "classification", "account type"]),
        ("Environment", ["environment", "env"]),
        ("StudioUrl", ["studio url", "wercs url", "url"]),
        ("SiteVersionAndPatch", ["site version", "studio version", "version and patch", "patch"]),
        ("ChemAdvisorVersionQuarter", ["chemadvisor", "chemadvisor version", "chemadvisor quarter"]),
        ("TransportDatabaseVersionQuarter", ["transport database", "transport db"]),
        ("CurrentContentVersion", ["current content version", "current content", "current quarter"]),
        ("RequestedContentVersion", ["requested content version", "requested content", "requested quarter", "target quarter"]),
        ("NumberOfRegions", ["number of regions", "region count", "expected regions"]),
        ("JapanRequirement", ["japan requirement", "japan"]),
        ("TransportationRequirement", ["transportation requirement", "transportation", "transport"]),
        ("PcnRequirement", ["pcn requirement", "pcn", "poison centre"]),
        ("CustomerCustomizations", ["customer customizations", "customizations", "customization"]),
        ("AdditionalCustomerInstructions", ["additional customer instructions", "additional instructions", "instructions"]),
        ("SpecialSynchronizationOrder", ["special synchronization order", "synchronization order", "sync order", "pcn order"])
    ];

    public static IReadOnlyList<ParsedTicketSnippet> ExtractFromLines(
        IEnumerable<(string Location, string Text)> lines)
    {
        var results = new List<ParsedTicketSnippet>();

        foreach (var (location, rawLine) in lines)
        {
            if (string.IsNullOrWhiteSpace(rawLine))
            {
                continue;
            }

            var line = rawLine.Trim();
            foreach (var (canonicalField, labels) in FieldMappings)
            {
                foreach (var label in labels)
                {
                    var match = Regex.Match(
                        line,
                        $@"^(?:[-*•]\s*)?{Regex.Escape(label)}\s*[:=\-]\s*(.+)$",
                        RegexOptions.IgnoreCase);

                    if (match.Success)
                    {
                        var val = match.Groups[1].Value.Trim();
                        results.Add(new ParsedTicketSnippet(canonicalField, val, line, location, false));
                        break;
                    }
                }
            }
        }

        return results;
    }
}

public sealed class DocxTicketParser : ITicketDocumentParser
{
    public bool CanParse(string extension) => extension.Equals(".docx", StringComparison.OrdinalIgnoreCase);

    public Task<TicketParseResult> ParseAsync(
        Stream documentStream,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        using var wordDoc = WordprocessingDocument.Open(documentStream, false);
        var body = wordDoc.MainDocumentPart?.Document.Body;
        if (body is null)
        {
            return Task.FromResult(new TicketParseResult(false, "DOCX body is empty.", []));
        }

        var lines = new List<(string Location, string Text)>();
        var paraIdx = 0;
        foreach (var para in body.Elements<Paragraph>())
        {
            paraIdx++;
            var text = para.InnerText?.Trim();
            if (!string.IsNullOrWhiteSpace(text))
            {
                lines.Add(($"Paragraph {paraIdx}", text));
            }
        }

        var tableIdx = 0;
        foreach (var table in body.Elements<Table>())
        {
            tableIdx++;
            var rowIdx = 0;
            foreach (var row in table.Elements<TableRow>())
            {
                rowIdx++;
                var cells = row.Elements<TableCell>()
                    .Select(c => c.InnerText?.Trim() ?? string.Empty)
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .ToList();
                if (cells.Count >= 2)
                {
                    lines.Add(($"Table {tableIdx} Row {rowIdx}", $"{cells[0].TrimEnd(':')}: {string.Join(" | ", cells.Skip(1))}"));
                }
            }
        }

        var snippets = TicketFieldPatternExtractor.ExtractFromLines(lines);
        return Task.FromResult(new TicketParseResult(snippets.Count > 0 || lines.Count > 0, snippets.Count == 0 ? "No structured fields matched in DOCX; manual review recommended." : null, snippets));
    }
}

public sealed class XlsxTicketParser : ITicketDocumentParser
{
    public bool CanParse(string extension) => extension.Equals(".xlsx", StringComparison.OrdinalIgnoreCase);

    public Task<TicketParseResult> ParseAsync(
        Stream documentStream,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        using var workbook = new XLWorkbook(documentStream);
        var lines = new List<(string Location, string Text)>();

        foreach (var ws in workbook.Worksheets)
        {
            var used = ws.RangeUsed();
            if (used is null)
            {
                continue;
            }

            foreach (var row in used.RowsUsed())
            {
                var cells = row.CellsUsed()
                    .Select(c => c.GetFormattedString()?.Trim() ?? string.Empty)
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .ToList();

                if (cells.Count == 1)
                {
                    lines.Add(($"{ws.Name}!Row{row.RowNumber()}", cells[0]));
                }
                else if (cells.Count >= 2)
                {
                    lines.Add(($"{ws.Name}!Row{row.RowNumber()}", $"{cells[0].TrimEnd(':')}: {string.Join(" | ", cells.Skip(1))}"));
                }
            }
        }

        var snippets = TicketFieldPatternExtractor.ExtractFromLines(lines);
        return Task.FromResult(new TicketParseResult(lines.Count > 0, snippets.Count == 0 ? "No labeled fields matched in XLSX ticket; manual review recommended." : null, snippets));
    }
}

public sealed class TextTicketParser : ITicketDocumentParser
{
    public bool CanParse(string extension) => extension.Equals(".txt", StringComparison.OrdinalIgnoreCase);

    public async Task<TicketParseResult> ParseAsync(
        Stream documentStream,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        using var reader = new StreamReader(documentStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        var text = await reader.ReadToEndAsync(cancellationToken);
        var lines = text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select((line, idx) => ($"Line {idx + 1}", line));

        var snippets = TicketFieldPatternExtractor.ExtractFromLines(lines);
        return new TicketParseResult(!string.IsNullOrWhiteSpace(text), snippets.Count == 0 ? "No labeled fields matched in text ticket." : null, snippets);
    }
}

public sealed class PdfTicketParser : ITicketDocumentParser
{
    public bool CanParse(string extension) => extension.Equals(".pdf", StringComparison.OrdinalIgnoreCase);

    public async Task<TicketParseResult> ParseAsync(
        Stream documentStream,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        using var ms = new MemoryStream();
        await documentStream.CopyToAsync(ms, cancellationToken);
        var raw = Encoding.Latin1.GetString(ms.ToArray());

        // Extract literal PDF text operators (Tj / TJ) when uncompressed; never fabricate if FlateDecode/scanned.
        var extractedTextLines = new List<(string Location, string Text)>();
        var idx = 0;
        foreach (Match match in Regex.Matches(raw, @"\(([^()]{3,200})\)\s*Tj"))
        {
            idx++;
            var cleaned = match.Groups[1].Value.Replace("\\(", "(").Replace("\\)", ")").Trim();
            if (!string.IsNullOrWhiteSpace(cleaned))
            {
                extractedTextLines.Add(($"PDF Text #{idx}", cleaned));
            }
        }

        var snippets = TicketFieldPatternExtractor.ExtractFromLines(extractedTextLines);
        if (snippets.Count == 0)
        {
            return new TicketParseResult(
                false,
                "PDF uses compressed streams or scanned images. Please review source PDF manually and confirm extracted values.",
                []);
        }

        return new TicketParseResult(true, null, snippets);
    }
}

public sealed class ImageTicketParser : ITicketDocumentParser
{
    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".tif", ".tiff", ".bmp"
    };

    public bool CanParse(string extension) => ImageExtensions.Contains(extension);

    public Task<TicketParseResult> ParseAsync(
        Stream documentStream,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new TicketParseResult(
            false,
            $"Image/screenshot '{fileName}' requires employee visual inspection (no OCR guess applied).",
            []));
    }
}
