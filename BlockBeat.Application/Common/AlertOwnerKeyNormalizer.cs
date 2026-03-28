using System.Text.RegularExpressions;

namespace BlockBeat.Application.Common;

public static partial class AlertOwnerKeyNormalizer
{
    private const int MaxLength = 128;

    /// <summary>
    /// Returns a safe owner key for SignalR groups, or null if invalid.
    /// </summary>
    public static string? Normalize(string? ownerKey)
    {
        if (string.IsNullOrWhiteSpace(ownerKey))
        {
            return null;
        }

        var trimmed = ownerKey.Trim();
        if (trimmed.Length > MaxLength)
        {
            return null;
        }

        return ValidOwnerKeyRegex().IsMatch(trimmed) ? trimmed : null;
    }

    [GeneratedRegex("^[a-zA-Z0-9_-]+$", RegexOptions.Compiled)]
    private static partial Regex ValidOwnerKeyRegex();
}
