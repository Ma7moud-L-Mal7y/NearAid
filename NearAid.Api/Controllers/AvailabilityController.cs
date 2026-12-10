using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NearAid.Api.Data;
using NearAid.Api.Services;
using NearAid.Shared.Constants;
using NearAid.Shared.DTOs;
using NetTopologySuite.Geometries;

namespace NearAid.Api.Controllers;

/// <summary>
/// Manages medic hourly availability and GPS location check-ins ("available for current hour only").
/// </summary>
[ApiController]
[Route("api/availability")]
[Authorize(Roles = AppRoles.Medic)]
public class AvailabilityController : ControllerBase
{
    private readonly AppDbContext _db;

    public AvailabilityController(AppDbContext db) => _db = db;

    [HttpPost]
    public async Task<ActionResult<AvailabilityResponse>> UpdateAvailability(
        UpdateAvailabilityRequest request,
        CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var now = DateTime.UtcNow;
        var expiresAt = GeoMath.EndOfCurrentHourUtc(now);

        var latest = await _db.MedicLocations
            .Where(m => m.UserId == userId)
            .OrderByDescending(m => m.RecordedAt)
            .FirstOrDefaultAsync(ct);

        if (!request.IsAvailable)
        {
            if (latest is not null)
            {
                latest.IsAvailable = false;
                latest.ExpiresAt = now;
                await _db.SaveChangesAsync(ct);
            }

            return Ok(new AvailabilityResponse
            {
                IsAvailable = false,
                RecordedAt = latest?.RecordedAt,
                AvailableUntilUtc = null
            });
        }

        if (latest is null)
        {
            latest = new MedicLocation
            {
                UserId = userId,
                Location = new Point(request.Longitude, request.Latitude) { SRID = 4326 },
                IsAvailable = true,
                RecordedAt = now,
                ExpiresAt = expiresAt
            };
            _db.MedicLocations.Add(latest);
        }
        else
        {
            latest.Location = new Point(request.Longitude, request.Latitude) { SRID = 4326 };
            latest.IsAvailable = true;
            latest.RecordedAt = now;
            latest.ExpiresAt = expiresAt;
        }

        await _db.SaveChangesAsync(ct);

        return Ok(new AvailabilityResponse
        {
            IsAvailable = true,
            RecordedAt = latest.RecordedAt,
            AvailableUntilUtc = latest.ExpiresAt
        });
    }

    [HttpGet]
    public async Task<ActionResult<AvailabilityResponse>> GetAvailability(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var now = DateTime.UtcNow;
        var latest = await _db.MedicLocations
            .Where(m => m.UserId == userId)
            .OrderByDescending(m => m.RecordedAt)
            .FirstOrDefaultAsync(ct);

        if (latest is null || !latest.IsAvailable || latest.ExpiresAt <= now)
        {
            return Ok(new AvailabilityResponse
            {
                IsAvailable = false,
                RecordedAt = latest?.RecordedAt,
                AvailableUntilUtc = null
            });
        }

        return Ok(new AvailabilityResponse
        {
            IsAvailable = true,
            RecordedAt = latest.RecordedAt,
            AvailableUntilUtc = latest.ExpiresAt
        });
    }
}
