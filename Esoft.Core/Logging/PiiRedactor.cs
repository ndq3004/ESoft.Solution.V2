using System.Text.RegularExpressions;

namespace ESoft.Core.Logging;

public static partial class PiiRedactor
{
    public static string Redact(string? value)
    {
        if (string.IsNullOrEmpty(value)) return value ?? string.Empty;
        var redacted = Email().Replace(value, "[REDACTED_EMAIL]");
        redacted = Bearer().Replace(redacted, "Bearer [REDACTED_TOKEN]");
        return Authorization().Replace(redacted, "Authorization: [REDACTED]");
    }
    [GeneratedRegex(@"(?i)\b[\w.+-]+@[\w-]+(?:\.[\w-]+)+\b")] private static partial Regex Email();
    [GeneratedRegex(@"(?i)bearer\s+[a-z0-9._~+\/-]+=*")] private static partial Regex Bearer();
    [GeneratedRegex(@"(?i)(authorization\s*[:=]\s*)[^,;\s]+") ] private static partial Regex Authorization();
}
