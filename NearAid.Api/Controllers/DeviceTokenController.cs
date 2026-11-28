using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NearAid.Api.Data;

namespace NearAid.Api.Controllers;

/// <summary>
/// Handles FCM device-token registration and removal.
/// The mobile client calls POST /api/device-token after sign-in to register
/// its FCM token, and DELETE on sign-out to unregister.
///
/// Student C – Milestone 2: FCM device-token registration.
/// </summary>
[ApiController]
[Route("api/device-token")]
[Authorize]
public class DeviceTokenController : ControllerBase
{
    private readonly AppDbContext _db;

    public DeviceTokenController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Register or update an FCM device token for the authenticated user.
    /// If the same token already exists for this user, updates the timestamp.
    /// If the token was registered by another user (device changed hands), reassigns it.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Register([FromBody] RegisterTokenRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Token))
            return BadRequest(new { message = "FCM token is required." });

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        // Check if this exact token already exists (for any user)
        var existing = await _db.DeviceTokens
            .FirstOrDefaultAsync(t => t.Token == request.Token, ct);

        if (existing is not null)
        {
            // Reassign to current user and update timestamp
            existing.UserId = userId;
            existing.Platform = request.Platform ?? "Android";
            existing.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            _db.DeviceTokens.Add(new DeviceToken
            {
                UserId = userId,
                Token = request.Token.Trim(),
                Platform = request.Platform ?? "Android",
                UpdatedAt = DateTime.UtcNow
            });
        }

        await _db.SaveChangesAsync(ct);
        return Ok(new { message = "Device token registered." });
    }

    /// <summary>
    /// Remove an FCM device token (e.g. on sign-out).
    /// </summary>
    [HttpDelete]
    public async Task<IActionResult> Unregister([FromBody] UnregisterTokenRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Token))
            return BadRequest(new { message = "FCM token is required." });

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        var token = await _db.DeviceTokens
            .FirstOrDefaultAsync(t => t.Token == request.Token && t.UserId == userId, ct);

        if (token is not null)
        {
            _db.DeviceTokens.Remove(token);
            await _db.SaveChangesAsync(ct);
        }

        return Ok(new { message = "Device token removed." });
    }
}

/// <summary>DTO for registering an FCM token.</summary>
public class RegisterTokenRequest
{
    public string Token { get; set; } = string.Empty;
    public string? Platform { get; set; }
}

/// <summary>DTO for unregistering an FCM token.</summary>
public class UnregisterTokenRequest
{
    public string Token { get; set; } = string.Empty;
}
