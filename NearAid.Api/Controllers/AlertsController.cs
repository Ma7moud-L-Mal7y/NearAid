using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NearAid.Api.Services;
using NearAid.Shared.Constants;
using NearAid.Shared.DTOs;
using NearAid.Shared.Enums;

namespace NearAid.Api.Controllers;

/// <summary>
/// Emergency alert endpoints: create alert (300 m), expand radius (600 m, 1 km),
/// accept (first-accept-wins), complete, cancel, and false-alarm with location deletion.
/// </summary>
[ApiController]
[Route("api/alerts")]
[Authorize]
public class AlertsController : ControllerBase
{
    private readonly AlertLifecycleService _lifecycle;

    public AlertsController(AlertLifecycleService lifecycle) => _lifecycle = lifecycle;

    [HttpPost]
    [Authorize(Roles = AppRoles.Requester)]
    public async Task<ActionResult<AlertResponse>> Create(CreateAlertRequest request, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var response = await _lifecycle.CreateAlertAsync(
            userId, request.Latitude, request.Longitude, request.Notes, ct);

        return Ok(response);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AlertResponse>> GetById(int id, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var response = await _lifecycle.GetAlertAsync(id, userId, ct);
        return response is null ? NotFound() : Ok(response);
    }

    [HttpPost("{id:int}/expand")]
    public async Task<ActionResult<AlertResponse>> Expand(int id, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var (found, _, response) = await _lifecycle.ExpandSearchAsync(id, userId, ct);
        return !found ? NotFound() : Ok(response);
    }

    [HttpPost("{id:int}/accept")]
    [Authorize(Roles = AppRoles.Medic)]
    public async Task<ActionResult<AlertResponse>> Accept(int id, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var (found, accepted, error, response) = await _lifecycle.AcceptAlertAsync(id, userId, ct);
        if (!found)
            return NotFound();

        if (!accepted)
            return Conflict(new { message = error });

        return Ok(response);
    }

    [HttpGet("incoming")]
    [Authorize(Roles = AppRoles.Medic)]
    public async Task<ActionResult<List<IncomingAlertDto>>> GetIncoming(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var items = await _lifecycle.GetIncomingAlertsForMedicAsync(userId, ct);
        return Ok(items);
    }

    [HttpPost("{id:int}/decline")]
    [Authorize(Roles = AppRoles.Medic)]
    public async Task<IActionResult> Decline(int id, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var (found, _) = await _lifecycle.DeclineAlertAsync(id, userId, ct);
        return !found ? NotFound() : Ok(new { alertId = id, status = "Declined" });
    }

    [HttpPost("{id:int}/en-route")]
    [Authorize(Roles = AppRoles.Medic)]
    public async Task<ActionResult<AlertResponse>> MarkEnRoute(int id, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var (found, allowed, error, response) = await _lifecycle.UpdateProgressStatusAsync(id, userId, AlertStatus.EnRoute, ct);
        if (!found) return NotFound();
        if (!allowed) return Forbid();
        if (error is not null) return BadRequest(new { message = error });
        return Ok(response);
    }

    [HttpPost("{id:int}/arrived")]
    [Authorize(Roles = AppRoles.Medic)]
    public async Task<ActionResult<AlertResponse>> MarkArrived(int id, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var (found, allowed, error, response) = await _lifecycle.UpdateProgressStatusAsync(id, userId, AlertStatus.Arrived, ct);
        if (!found) return NotFound();
        if (!allowed) return Forbid();
        if (error is not null) return BadRequest(new { message = error });
        return Ok(response);
    }

    [HttpPost("{id:int}/complete")]
    public async Task<ActionResult<AlertResponse>> Complete(int id, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var (found, allowed, response) = await _lifecycle.CloseAndDeleteLocationAsync(
            id, userId, AlertStatus.Closed, null, ct);

        if (!found)
            return NotFound();

        return !allowed ? Forbid() : Ok(response);
    }

    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = $"{AppRoles.Requester},{AppRoles.Medic}")]
    public async Task<ActionResult<AlertResponse>> Cancel(int id, CancelAlertRequest? request, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        if (User.IsInRole(AppRoles.Medic))
        {
            var (medicFound, medicAllowed, medicResponse) = await _lifecycle.MedicCancelAlertAsync(
                id, userId, request?.Reason, ct);

            if (!medicFound)
                return NotFound();

            return !medicAllowed ? Forbid() : Ok(medicResponse);
        }

        var status = request?.IsFalseAlarm == true ? AlertStatus.FalseAlarm : AlertStatus.Cancelled;
        var (found, allowed, response) = await _lifecycle.CloseAndDeleteLocationAsync(
            id, userId, status, request?.Reason, ct);

        if (!found)
            return NotFound();

        return !allowed ? Forbid() : Ok(response);
    }

    [HttpPost("{id:int}/false-alarm")]
    [Authorize(Roles = AppRoles.Requester)]
    public async Task<ActionResult<AlertResponse>> FalseAlarm(int id, CancelAlertRequest? request, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var (found, allowed, response) = await _lifecycle.CloseAndDeleteLocationAsync(
            id, userId, AlertStatus.FalseAlarm, request?.Reason, ct);

        if (!found)
            return NotFound();

        return !allowed ? Forbid() : Ok(response);
    }
}
