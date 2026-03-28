namespace BlockBeat.Application.Common;

public static class AssetIdNormalizer
{
    public static string? Normalize(string? assetId)
    {
        if (string.IsNullOrWhiteSpace(assetId))
        {
            return null;
        }

        return assetId.Trim().ToLowerInvariant();
    }
}
