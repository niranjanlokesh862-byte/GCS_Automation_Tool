namespace GcsAutomation.Infrastructure.Excel;

using System.Text.Json;
using ClosedXML.Excel;
using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Application.Trackers;

public sealed class ClosedXmlTrackerWorkbookService : ITrackerWorkbookService
{
    private readonly IDocumentStorageService? _storage;

    public ClosedXmlTrackerWorkbookService(IDocumentStorageService? storage = null)
    {
        _storage = storage;
    }

    public Task<TrackerWorkbookSchemaDto> DiscoverSchemaAsync(
        Stream workbookStream,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        using var workbook = new XLWorkbook(workbookStream);
        var sheets = new List<WorksheetSchemaDto>(workbook.Worksheets.Count);

        foreach (var ws in workbook.Worksheets)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var used = ws.RangeUsed();
            var usedRows = used?.RowCount() ?? 0;
            var usedCols = used?.ColumnCount() ?? 0;
            var (headerRowNumber, headers) = ExtractHeaders(ws, used);
            var formulaCount = ws.CellsUsed(c => c.HasFormula).Count();
            var validations = ExtractValidations(ws);

            sheets.Add(new WorksheetSchemaDto(
                ws.Name,
                ws.Visibility.ToString(),
                usedRows,
                usedCols,
                headerRowNumber,
                headers,
                formulaCount,
                validations));
        }

        return Task.FromResult(new TrackerWorkbookSchemaDto(fileName, sheets.Count, sheets));
    }

    public Task<WorksheetPreviewDto> PreviewWorksheetAsync(
        Stream workbookStream,
        string? worksheetName = null,
        int maxRows = 100,
        int maxColumns = 30,
        CancellationToken cancellationToken = default)
    {
        using var workbook = new XLWorkbook(workbookStream);
        var ws = string.IsNullOrWhiteSpace(worksheetName)
            ? workbook.Worksheets.FirstOrDefault()
            : workbook.Worksheets.FirstOrDefault(w => w.Name.Equals(worksheetName, StringComparison.OrdinalIgnoreCase));

        if (ws is null)
        {
            throw new InvalidOperationException($"Worksheet '{worksheetName}' was not found in the uploaded workbook.");
        }

        var used = ws.RangeUsed();
        var totalRows = used?.RowCount() ?? 0;
        var totalCols = used?.ColumnCount() ?? 0;
        var (_, headers) = ExtractHeaders(ws, used);
        var validations = ExtractValidations(ws);

        var rows = new List<PreviewRowDto>();
        var isTruncated = false;

        if (used is not null)
        {
            var firstRow = used.FirstRow().RowNumber();
            var lastRow = Math.Min(used.LastRow().RowNumber(), firstRow + maxRows - 1);
            var firstCol = used.FirstColumn().ColumnNumber();
            var lastCol = Math.Min(used.LastColumn().ColumnNumber(), firstCol + maxColumns - 1);

            isTruncated = used.LastRow().RowNumber() > lastRow || used.LastColumn().ColumnNumber() > lastCol;

            for (var r = firstRow; r <= lastRow; r++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var cells = new List<PreviewCellDto>();
                for (var c = firstCol; c <= lastCol; c++)
                {
                    var cell = ws.Cell(r, c);
                    var display = SafeGetDisplayValue(cell);
                    cells.Add(new PreviewCellDto(
                        XLHelper.GetColumnLetterFromNumber(c),
                        cell.Address.ToStringRelative(),
                        display,
                        cell.HasFormula,
                        cell.HasFormula ? cell.FormulaA1 : null));
                }
                rows.Add(new PreviewRowDto(r, cells));
            }
        }

        return Task.FromResult(new WorksheetPreviewDto(
            ws.Name,
            ws.Visibility.ToString(),
            totalRows,
            totalCols,
            isTruncated,
            headers,
            validations,
            rows));
    }

    public Task<IReadOnlyList<(string WorksheetName, string CellAddress, string? PreviousValue, string NewValue)>> UpdateRegionRowCellAsync(
        string workingCopyRelativePath,
        string worksheetName,
        string regionColumnLetter,
        string regionCode,
        string targetColumnLetter,
        string newValue,
        CancellationToken cancellationToken = default)
    {
        if (_storage is null)
        {
            return Task.FromResult<IReadOnlyList<(string, string, string?, string)>>([]);
        }

        var absPath = _storage.ResolveWorkingCopyAbsolutePath(workingCopyRelativePath);
        var updates = new List<(string WorksheetName, string CellAddress, string? PreviousValue, string NewValue)>();

        using var workbook = new XLWorkbook(absPath);
        var ws = workbook.Worksheets.FirstOrDefault(w => w.Name.Equals(worksheetName, StringComparison.OrdinalIgnoreCase));
        if (ws is null)
        {
            return Task.FromResult<IReadOnlyList<(string, string, string?, string)>>(updates);
        }

        var used = ws.RangeUsed();
        if (used is null)
        {
            return Task.FromResult<IReadOnlyList<(string, string, string?, string)>>(updates);
        }

        var regionColNum = XLHelper.GetColumnNumberFromLetter(regionColumnLetter);
        var targetColNum = XLHelper.GetColumnNumberFromLetter(targetColumnLetter);

        foreach (var row in used.RowsUsed())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var regionCell = ws.Cell(row.RowNumber(), regionColNum);
            var cellText = SafeGetDisplayValue(regionCell).Trim();
            if (!cellText.Equals(regionCode.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var targetCell = ws.Cell(row.RowNumber(), targetColNum);
            if (targetCell.HasFormula)
            {
                // Never overwrite existing Excel formulas.
                continue;
            }

            var prev = SafeGetDisplayValue(targetCell);
            targetCell.Value = newValue;
            updates.Add((ws.Name, targetCell.Address.ToStringRelative(), prev, newValue));
        }

        if (updates.Count > 0)
        {
            workbook.Save();
        }

        return Task.FromResult<IReadOnlyList<(string, string, string?, string)>>(updates);
    }

    private static (int? HeaderRowNumber, IReadOnlyList<string> Headers) ExtractHeaders(
        IXLWorksheet ws,
        IXLRange? used)
    {
        if (used is null)
        {
            return (null, []);
        }

        var firstRowNum = used.FirstRow().RowNumber();
        var lastRowNum = Math.Min(used.LastRow().RowNumber(), firstRowNum + 10);
        var firstCol = used.FirstColumn().ColumnNumber();
        var lastCol = Math.Min(used.LastColumn().ColumnNumber(), firstCol + 40);

        for (var r = firstRowNum; r <= lastRowNum; r++)
        {
            var values = new List<string>();
            for (var c = firstCol; c <= lastCol; c++)
            {
                values.Add(SafeGetDisplayValue(ws.Cell(r, c)));
            }

            if (values.Any(v => !string.IsNullOrWhiteSpace(v)))
            {
                return (r, values);
            }
        }

        return (null, []);
    }

    private static IReadOnlyList<DataValidationRuleDto> ExtractValidations(IXLWorksheet ws)
    {
        var list = new List<DataValidationRuleDto>();
        foreach (var dv in ws.DataValidations)
        {
            var ranges = string.Join(", ", dv.Ranges.Select(r => r.RangeAddress.ToStringRelative()));
            list.Add(new DataValidationRuleDto(
                ranges,
                dv.AllowedValues.ToString(),
                string.IsNullOrWhiteSpace(dv.Value) ? null : dv.Value));
        }
        return list;
    }

    private static string SafeGetDisplayValue(IXLCell cell)
    {
        try
        {
            return cell.GetFormattedString() ?? string.Empty;
        }
        catch
        {
            return cell.CachedValue.ToString();
        }
    }
}

public sealed class ClosedXmlRegionInstructionParser : IRegionInstructionParser
{
    public Task<string> ParseSummaryJsonAsync(
        Stream workbookStream,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        using var workbook = new XLWorkbook(workbookStream);
        var worksheets = workbook.Worksheets.Select(ws =>
        {
            var used = ws.RangeUsed();
            var sampleRows = used is null
                ? []
                : used.RowsUsed().Take(25).Select(r =>
                    r.CellsUsed().Select(c => c.GetString()).Where(s => !string.IsNullOrWhiteSpace(s)).ToList()).ToList();

            return new
            {
                WorksheetName = ws.Name,
                Visibility = ws.Visibility.ToString(),
                RowCount = used?.RowCount() ?? 0,
                SampleRows = sampleRows
            };
        }).ToList();

        var summary = new
        {
            FileName = fileName,
            AuthorityNote = "Supporting reference only. Customer Studio is the source of truth for regions.",
            WorksheetCount = worksheets.Count,
            Worksheets = worksheets
        };

        return Task.FromResult(JsonSerializer.Serialize(summary));
    }
}
