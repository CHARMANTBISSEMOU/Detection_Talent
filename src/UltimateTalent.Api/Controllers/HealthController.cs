using Microsoft.AspNetCore.Mvc;
using UltimateTalent.Infrastructure.Persistence;
using UltimateTalent.Shared.Contracts;

namespace UltimateTalent.Api.Controllers;

[ApiController]
[Route(ApiRoutes.Health)]
public sealed class HealthController : ControllerBase
{
    private readonly UltimateTalentDbContext _db;

    public HealthController(UltimateTalentDbContext db) => _db = db;

    /// <summary>Vérifie que l'API répond et que la base PostgreSQL est joignable.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(HealthResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<HealthResponse>> Get(CancellationToken cancellationToken)
    {
        var databaseReachable = await _db.Database.CanConnectAsync(cancellationToken);
        var version = typeof(HealthController).Assembly.GetName().Version?.ToString() ?? "0.0.0";
        return Ok(new HealthResponse(databaseReachable ? "Healthy" : "Degraded", version, DateTime.UtcNow, databaseReachable));
    }
}
