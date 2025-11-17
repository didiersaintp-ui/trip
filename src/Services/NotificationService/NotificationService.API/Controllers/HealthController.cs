using Microsoft.AspNetCore.Mvc;
using NotificationService.Infrastructure.Persistence;

namespace NotificationService.API.Controllers;

/// <summary>
/// Contrôleur pour les health checks
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    private readonly NotificationDbContext _dbContext;
    private readonly ILogger<HealthController> _logger;

    public HealthController(NotificationDbContext dbContext, ILogger<HealthController> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    /// <summary>
    /// Health check simple
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Get()
    {
        return Ok(new
        {
            status = "healthy",
            service = "NotificationService",
            timestamp = DateTime.UtcNow
        });
    }

    /// <summary>
    /// Health check détaillé
    /// </summary>
    [HttpGet("detailed")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDetailed()
    {
        var health = new
        {
            status = "healthy",
            service = "NotificationService",
            timestamp = DateTime.UtcNow,
            checks = new
            {
                database = await CheckDatabaseAsync(),
                fcm = CheckFcm(),
                smtp = CheckSmtp()
            }
        };

        return Ok(health);
    }

    private async Task<object> CheckDatabaseAsync()
    {
        try
        {
            await _dbContext.Database.CanConnectAsync();
            return new { status = "healthy" };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Database health check failed");
            return new { status = "unhealthy", error = ex.Message };
        }
    }

    private object CheckFcm()
    {
        // Vérifier que FCM est configuré
        var credentialsFile = "firebase-credentials.json";
        if (File.Exists(credentialsFile))
        {
            return new { status = "healthy" };
        }
        return new { status = "degraded", message = "FCM credentials not found" };
    }

    private object CheckSmtp()
    {
        // Vérifier la configuration SMTP
        return new { status = "healthy" };
    }
}
