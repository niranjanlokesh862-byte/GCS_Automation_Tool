namespace GcsAutomation.Infrastructure.Storage;

using System.Security.Cryptography;
using GcsAutomation.Application.Common.Interfaces;
using Microsoft.Extensions.Configuration;

public sealed class LocalImmutableDocumentStorageService : IDocumentStorageService
{
    private readonly string _storageRoot;

    public LocalImmutableDocumentStorageService(IConfiguration configuration)
    {
        var configured = configuration["Storage:ImmutableUploadsRoot"];
        _storageRoot = string.IsNullOrWhiteSpace(configured) || configured.StartsWith('<')
            ? Path.Combine(AppContext.BaseDirectory, "App_Data", "Uploads")
            : configured;

        Directory.CreateDirectory(_storageRoot);
    }

    public async Task<StoredFileMetadata> SaveImmutableOriginalAsync(
        Guid updateJobId,
        UploadCategory category,
        string originalFileName,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        var safeName = SanitizeFileName(originalFileName);
        var relDir = Path.Combine(updateJobId.ToString("N"), "originals", category.ToString());
        var absDir = Path.Combine(_storageRoot, relDir);
        Directory.CreateDirectory(absDir);

        var uniqueName = $"{Guid.NewGuid():N}_{safeName}";
        var relPath = Path.Combine(relDir, uniqueName);
        var absPath = Path.Combine(_storageRoot, relPath);

        content.Position = 0;
        await using (var fs = new FileStream(absPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            await content.CopyToAsync(fs, cancellationToken);
        }

        string hash;
        long size;
        await using (var readStream = new FileStream(absPath, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            size = readStream.Length;
            var hashBytes = await SHA256.HashDataAsync(readStream, cancellationToken);
            hash = Convert.ToHexString(hashBytes).ToLowerInvariant();
        }

        File.SetAttributes(absPath, File.GetAttributes(absPath) | FileAttributes.ReadOnly);
        return new StoredFileMetadata(relPath, hash, size);
    }

    public async Task<string> CreateWorkingCopyAsync(
        Guid updateJobId,
        string originalRelativePath,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        var absOriginal = ResolveSafePath(originalRelativePath);
        var safeName = SanitizeFileName(fileName);
        var relDir = Path.Combine(updateJobId.ToString("N"), "working");
        var absDir = Path.Combine(_storageRoot, relDir);
        Directory.CreateDirectory(absDir);

        var relWorking = Path.Combine(relDir, $"{Guid.NewGuid():N}_{safeName}");
        var absWorking = Path.Combine(_storageRoot, relWorking);

        await using var source = new FileStream(absOriginal, FileMode.Open, FileAccess.Read, FileShare.Read);
        await using var dest = new FileStream(absWorking, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await source.CopyToAsync(dest, cancellationToken);

        return relWorking;
    }

    public async Task<string> FinalizeCompletedCopyAsync(
        Guid updateJobId,
        string workingCopyRelativePath,
        string originalFileName,
        CancellationToken cancellationToken = default)
    {
        var absWorking = ResolveSafePath(workingCopyRelativePath);
        var safeName = SanitizeFileName(originalFileName);
        var relDir = Path.Combine(updateJobId.ToString("N"), "completed");
        var absDir = Path.Combine(_storageRoot, relDir);
        Directory.CreateDirectory(absDir);

        var relCompleted = Path.Combine(relDir, $"Completed_{Guid.NewGuid():N}_{safeName}");
        var absCompleted = Path.Combine(_storageRoot, relCompleted);

        await using var source = new FileStream(absWorking, FileMode.Open, FileAccess.Read, FileShare.Read);
        await using var dest = new FileStream(absCompleted, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await source.CopyToAsync(dest, cancellationToken);

        return relCompleted;
    }

    public Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken = default)
    {
        var absPath = ResolveSafePath(relativePath);
        Stream stream = new FileStream(absPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Task.FromResult(stream);
    }

    public string ResolveWorkingCopyAbsolutePath(string relativePath)
    {
        var absPath = ResolveSafePath(relativePath);
        if (File.GetAttributes(absPath).HasFlag(FileAttributes.ReadOnly))
        {
            throw new InvalidOperationException("Cannot modify an immutable original file.");
        }
        return absPath;
    }

    private string ResolveSafePath(string relativePath)
    {
        var fullRoot = Path.GetFullPath(_storageRoot);
        var candidate = Path.GetFullPath(Path.Combine(fullRoot, relativePath));
        if (!candidate.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Invalid storage relative path.");
        }
        return candidate;
    }

    private static string SanitizeFileName(string fileName)
    {
        var nameOnly = Path.GetFileName(fileName);
        var invalid = Path.GetInvalidFileNameChars();
        return string.Concat(nameOnly.Select(c => invalid.Contains(c) ? '_' : c));
    }
}
