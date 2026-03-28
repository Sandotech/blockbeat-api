namespace BlockBeat.Application.Common;

public static class HubGroupNames
{
    public static string Asset(string normalizedAssetId) => $"asset:{normalizedAssetId}";

    public static string Alerts(string normalizedOwnerKey) => $"alerts:{normalizedOwnerKey}";
}
