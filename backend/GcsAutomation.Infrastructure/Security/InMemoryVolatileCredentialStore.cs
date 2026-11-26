namespace GcsAutomation.Infrastructure.Security;

using System.Collections.Concurrent;
using System.Text;
using GcsAutomation.Application.Common.Interfaces;
using Microsoft.AspNetCore.DataProtection;

/// <summary>
/// Short-lived encrypted in-memory store for Studio credentials.
/// Never persists credentials to SQL Server, disk, logs, or SignalR messages.
/// </summary>
public sealed class InMemoryVolatileCredentialStore : IVolatileCredentialStore
{
    private readonly IDataProtector _protector;
    private readonly ConcurrentDictionary<Guid, ProtectedEntry> _entries = new();

    private sealed record ProtectedEntry(
        byte[] ProtectedUsername,
        byte[] ProtectedPassword,
        DateTimeOffset ExpiresAtUtc);

    public InMemoryVolatileCredentialStore(IDataProtectionProvider dataProtectionProvider)
    {
        _protector = dataProtectionProvider.CreateProtector("GcsAutomation.VolatileStudioCredentials.v1");
    }

    public void Store(Guid updateJobId, string username, string password, TimeSpan lifetime)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(username);
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        var protectedUser = _protector.Protect(Encoding.UTF8.GetBytes(username));
        var protectedPass = _protector.Protect(Encoding.UTF8.GetBytes(password));
        var expiresAt = DateTimeOffset.UtcNow.Add(lifetime);

        _entries[updateJobId] = new ProtectedEntry(protectedUser, protectedPass, expiresAt);
    }

    public VolatileStudioCredential? Retrieve(Guid updateJobId)
    {
        if (!_entries.TryGetValue(updateJobId, out var entry))
        {
            return null;
        }

        if (DateTimeOffset.UtcNow >= entry.ExpiresAtUtc)
        {
            Clear(updateJobId);
            return null;
        }

        var username = Encoding.UTF8.GetString(_protector.Unprotect(entry.ProtectedUsername));
        var password = Encoding.UTF8.GetString(_protector.Unprotect(entry.ProtectedPassword));
        return new VolatileStudioCredential(username, password, entry.ExpiresAtUtc);
    }

    public void Clear(Guid updateJobId)
    {
        if (_entries.TryRemove(updateJobId, out var removed))
        {
            Array.Clear(removed.ProtectedUsername);
            Array.Clear(removed.ProtectedPassword);
        }
    }
}
