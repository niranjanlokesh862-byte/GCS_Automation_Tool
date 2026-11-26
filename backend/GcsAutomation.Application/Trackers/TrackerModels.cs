namespace GcsAutomation.Application.Trackers;

public sealed record DataValidationRuleDto(
    string RangeAddress,
    string ValidationType,
    string? FormulaOrValues);

public sealed record WorksheetSchemaDto(
    string Name,
    string Visibility,
    int UsedRows,
    int UsedColumns,
    int? HeaderRowNumber,
    IReadOnlyList<string> Headers,
    int FormulaCount,
    IReadOnlyList<DataValidationRuleDto> DataValidations);

public sealed record TrackerWorkbookSchemaDto(
    string FileName,
    int WorksheetCount,
    IReadOnlyList<WorksheetSchemaDto> Worksheets);

public sealed record PreviewCellDto(
    string ColumnLetter,
    string CellAddress,
    string DisplayValue,
    bool HasFormula,
    string? FormulaText);

public sealed record PreviewRowDto(
    int RowNumber,
    IReadOnlyList<PreviewCellDto> Cells);

public sealed record WorksheetPreviewDto(
    string WorksheetName,
    string Visibility,
    int TotalRows,
    int TotalColumns,
    bool IsTruncated,
    IReadOnlyList<string> Headers,
    IReadOnlyList<DataValidationRuleDto> DataValidations,
    IReadOnlyList<PreviewRowDto> Rows);

public sealed record CellUpdateInstruction(
    string WorksheetName,
    string CellAddress,
    string NewValue,
    string? RegionCode = null);
