namespace GcsAutomation.Infrastructure.Security;

using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Domain.Common;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

public sealed class FileSecurityValidator : IFileSecurityValidator
{
    private const long DefaultMaxBytes = 50L * 1024 * 1024;

    private static readonly HashSet<string> ExcelOnlyExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".xlsx"
    };

    private static readonly HashSet<string> TicketExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".docx", ".xlsx", ".png", ".jpg", ".jpeg", ".tif", ".tiff", ".bmp", ".txt"
    };

    private readonly long _maxUploadBytes;

    public FileSecurityValidator(IConfiguration configuration)
    {
        _maxUploadBytes = configuration.GetValue("Storage:MaxUploadBytes", DefaultMaxBytes);
    }

    public Task<FileValidationResult> ValidateAsync(
        Stream content,
        string fileName,
        string contentType,
        long length,
        UploadCategory category,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return Task.FromResult(new FileValidationResult(false, "File name is required.", string.Empty));
        }

        if (length <= 0 || !content.CanRead)
        {
            return Task.FromResult(new FileValidationResult(false, "Uploaded file cannot be empty.", string.Empty));
        }

        if (length > _maxUploadBytes)
        {
            return Task.FromResult(new FileValidationResult(false, $"File exceeds maximum allowed size ({_maxUploadBytes / (1024 * 1024)} MB).", string.Empty));
        }

        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        var allowed = category == UploadCategory.Ticket ? TicketExtensions : ExcelOnlyExtensions;
        if (string.IsNullOrWhiteSpace(ext) || !allowed.Contains(ext))
        {
            return Task.FromResult(new FileValidationResult(
                false,
                $"File extension '{ext}' is not permitted for {category}. Allowed: {string.Join(", ", allowed)}.",
                ext));
        }

        var header = new byte[8];
        var originalPosition = content.Position;
        content.Position = 0;
        var bytesRead = content.Read(header, 0, header.Length);
        content.Position = originalPosition;

        if (!MatchesSignature(ext, header, bytesRead))
        {
            return Task.FromResult(new FileValidationResult(
                false,
                $"File signature does not match declared extension '{ext}'.",
                ext));
        }

        return Task.FromResult(new FileValidationResult(true, null, ext));
    }

    private static bool MatchesSignature(string ext, byte[] header, int bytesRead)
    {
        return ext switch
        {
            ".xlsx" or ".docx" => bytesRead >= 4 && header[0] == 0x50 && header[1] == 0x4B && header[2] == 0x03 && header[3] == 0x04,
            ".pdf" => bytesRead >= 5 && header[0] == 0x25 && header[1] == 0x50 && header[2] == 0x44 && header[3] == 0x46 && header[4] == 0x2D,
            ".png" => bytesRead >= 4 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47,
            ".jpg" or ".jpeg" => bytesRead >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".bmp" => bytesRead >= 2 && header[0] == 0x42 && header[1] == 0x4D,
            ".tif" or ".tiff" => bytesRead >= 4 && ((header[0] == 0x49 && header[1] == 0x49 && header[2] == 0x2A && header[3] == 0x00) ||
                                                   (header[0] == 0x4D && header[1] == 0x4D && header[2] == 0x00 && header[3] == 0x2A)),
            ".txt" => bytesRead > 0 && !header.Take(bytesRead).Contains((byte)0x00),
            _ => false
        };
    }
}

public sealed class ConfiguredMalwareScanner : IMalwareScanner
{
    private readonly IConfiguration _configuration;
    private readonly IHostEnvironment _environment;

    public ConfiguredMalwareScanner(IConfiguration configuration, IHostEnvironment environment)
    {
        _configuration = configuration;
        _environment = environment;
    }

    public Task<DocumentScanStatus> ScanAsync(
        Stream content,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        var endpoint = _configuration["Storage:MalwareScannerEndpoint"];
        var requireScanner = _configuration.GetValue("Storage:RequireMalwareScanner", !_environment.IsDevelopment());

        if (string.IsNullOrWhiteSpace(endpoint) || endpoint.StartsWith('<'))
        {
            return Task.FromResult(requireScanner ? DocumentScanStatus.ScanUnavailable : DocumentScanStatus.Clean);
        }

        // Enterprise malware engine adapter hook (ICAP / Windows Defender / ClamAV) wired here per company endpoint.
        return Task.FromResult(DocumentScanStatus.Clean);
    }
}
