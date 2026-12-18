using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using NearAid.Api.Data;
using NearAid.Api.Services;
using NearAid.Shared.Constants;
using NearAid.Shared.DTOs;
using NearAid.Shared.Enums;

namespace NearAid.Api.Controllers;

/// <summary>
/// Endpoints for medics to upload verification documents and check their approval status.
/// </summary>
[ApiController]
[Route("api/medic")]
[Authorize(Roles = AppRoles.Medic)]
public class MedicController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly DocumentStorageService _storage;

    public MedicController(AppDbContext db, DocumentStorageService storage)
    {
        _db = db;
        _storage = storage;
    }

    [HttpPost("documents")]
    [EnableRateLimiting("upload")]
    public async Task<IActionResult> UploadDocument(IFormFile file, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var (isValid, error) = DocumentStorageService.ValidateFile(file);
        if (!isValid)
            return BadRequest(new { message = error });

        var profile = await _db.MedicProfiles
            .Include(p => p.Documents)
            .FirstOrDefaultAsync(p => p.UserId == userId, ct);
        if (profile is null)
        {
            profile = new MedicProfile
            {
                UserId = userId,
                Status = VerificationStatus.Pending,
                Level = MedicLevel.None,
                SubmittedAt = DateTime.UtcNow
            };
            _db.MedicProfiles.Add(profile);
            await _db.SaveChangesAsync(ct);
        }
        else if (profile.Status == VerificationStatus.Rejected)
        {
            // Allow rejected medics to re-submit new documents for review.
            profile.Status = VerificationStatus.Pending;
            profile.RejectionReason = null;
            profile.ReviewedAt = null;
            profile.SubmittedAt = DateTime.UtcNow;
        }
        else if (profile.Documents.Count == 0)
        {
            profile.SubmittedAt = DateTime.UtcNow;
        }

        var storedName = await _storage.SaveAsync(file, ct);

        var doc = new MedicDocument
        {
            MedicProfileId = profile.Id,
            OriginalFileName = Path.GetFileName(file.FileName),
            StoredFileName = storedName,
            ContentType = file.ContentType,
            SizeBytes = file.Length,
            UploadedAt = DateTime.UtcNow
        };

        _db.MedicDocuments.Add(doc);
        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            doc.Id,
            doc.OriginalFileName,
            doc.ContentType,
            doc.SizeBytes,
            doc.UploadedAt,
            Status = profile.Status.ToString()
        });
    }

    [HttpGet("status")]
    public async Task<ActionResult<MedicStatusResponse>> GetStatus(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var profile = await _db.MedicProfiles
            .Include(p => p.Documents)
            .FirstOrDefaultAsync(p => p.UserId == userId, ct);

        if (profile is null)
            return NotFound(new { message = "Medic profile not found." });

        return Ok(new MedicStatusResponse
        {
            Status = profile.Status,
            AssignedLevel = profile.Level,
            RejectionReason = profile.RejectionReason,
            SubmittedAt = profile.SubmittedAt,
            ReviewedAt = profile.ReviewedAt,
            DocumentCount = profile.Documents.Count
        });
    }
}
