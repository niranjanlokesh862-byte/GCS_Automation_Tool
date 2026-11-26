namespace GcsAutomation.Infrastructure.Security;

using System.Text.RegularExpressions;
using GcsAutomation.Application.Common.Interfaces;

/// <summary>
/// Scrubs credentials, OTPs, cookies, and bearer tokens before persistence, logging, or SignalR emission.
/// </summary>
public sealed partial class RegexSecretRedactor : ISecretRedactor
{
    private const string RedactedMarker = "[REDACTED]";

    public string Redact(string? input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return string.Empty;
        }

        var result = BearerTokenRegex().Replace(input, "Bearer " + RedactedMarker);
        result = KeyValueSecretRegex().Replace(result, "$1=" + RedactedMarker);
        result = JsonSecretRegex().Replace(result, "\"$1\": \"" + RedactedMarker + "\"");
        return result;
    }

    [GeneratedRegex(@"(?i)\b(password|pwd|passcode|otp|totp|secret|token|cookie|set-cookie|authorization)\s*[:=]\s*([^\s;,&""']+)", RegexOptions.Compiled)]
    private static partial Regex KeyValueSecretRegex();

    [GeneratedRegex(@"(?i)""(password|pwd|passcode|otp|totp|secret|token|cookie|sessionToken|authToken)""\s*:\s*""([^""]*)""", RegexOptions.Compiled)]
    private static partial Regex JsonSecretRegex();

    [GeneratedRegex(@"(?i)\bBearer\s+[A-Za-z0-9\-._~+/]+=*", RegexOptions.Compiled)]
    private static partial Regex BearerTokenRegex();
}
