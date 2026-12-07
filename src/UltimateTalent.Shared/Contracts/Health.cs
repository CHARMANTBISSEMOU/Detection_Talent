namespace UltimateTalent.Shared.Contracts;

public static class ApiRoutes
{
    public const string Health = "api/v1/health";
}

/// <summary>Réponse du point de contrôle de l'API, partagée entre l'API et le client Desktop.</summary>
public sealed record HealthResponse(string Status, string Version, DateTime UtcTime, bool DatabaseReachable);
