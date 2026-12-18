using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NearAid.Api.Data;
using NearAid.Api.Services;
using NearAid.Shared.Constants;
using NearAid.Shared.Enums;

namespace NearAid.Api.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class MedicsController : Controller
{
    private readonly AppDbContext _db;
    private readonly DocumentStorageService _storage;
    private readonly VerificationNotifier _notifier;

    public MedicsController(AppDbContext db, DocumentStorageService storage, VerificationNotifier notifier)
    {
        _db = db;
        _storage = storage;
        _notifier = notifier;
    }

    [HttpGet]
    public async Task<IActionResult> Index(VerificationStatus? status = VerificationStatus.Pending, CancellationToken ct = default)
    {
        var query = _db.MedicProfiles
            .Include(p => p.User)
            .Include(p => p.Documents)
            .Where(p => p.Status != VerificationStatus.Pending || p.Documents.Any())
            .AsQueryable();

        if (status.HasValue)
            query = query.Where(p => p.Status == status.Value);

        var medics = await query
            .OrderByDescending(p => p.SubmittedAt)
            .ToListAsync(ct);

        ViewBag.SelectedStatus = status;
        return View(medics);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var profile = await _db.MedicProfiles
            .Include(p => p.User)
            .Include(p => p.Documents)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

        if (profile is null)
            return NotFound();

        ViewBag.AuditLogs = await _db.AdminAuditLogs
            .Include(a => a.AdminUser)
            .Where(a => a.MedicProfileId == id)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync(ct);

        return View(profile);
    }

    [HttpGet]
    public async Task<IActionResult> Document(int documentId, CancellationToken ct)
    {
        var doc = await _db.MedicDocuments.FirstOrDefaultAsync(d => d.Id == documentId, ct);
        if (doc is null)
            return NotFound();

        var stream = _storage.OpenRead(doc.StoredFileName);
        if (stream is null)
            return NotFound("Document file is missing from storage.");

        return File(stream, doc.ContentType, doc.OriginalFileName);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id, MedicLevel level, string? notes, CancellationToken ct)
    {
        var profile = await _db.MedicProfiles.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (profile is null)
            return NotFound();

        if (level == MedicLevel.None)
        {
            TempData["Error"] = "Please select a valid medic level (FirstAider, Nurse, or Doctor).";
            return RedirectToAction(nameof(Details), new { id });
        }

        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        profile.Status = VerificationStatus.Approved;
        profile.Level = level;
        profile.RejectionReason = null;
        profile.ReviewedAt = DateTime.UtcNow;

        _db.AdminAuditLogs.Add(new AdminAuditLog
        {
            AdminUserId = adminId,
            MedicProfileId = profile.Id,
            Action = "Approved",
            AssignedLevel = level.ToString(),
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(ct);

        // Student C – M2: notify the medic via FCM push + SignalR
        await _notifier.NotifyApprovedAsync(profile.UserId, level);

        TempData["Success"] = $"Medic approved as {level}.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string reason, CancellationToken ct)
    {
        var profile = await _db.MedicProfiles.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (profile is null)
            return NotFound();

        if (string.IsNullOrWhiteSpace(reason))
        {
            TempData["Error"] = "A rejection reason is required.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        profile.Status = VerificationStatus.Rejected;
        profile.Level = MedicLevel.None;
        profile.RejectionReason = reason.Trim();
        profile.ReviewedAt = DateTime.UtcNow;

        _db.AdminAuditLogs.Add(new AdminAuditLog
        {
            AdminUserId = adminId,
            MedicProfileId = profile.Id,
            Action = "Rejected",
            AssignedLevel = null,
            Notes = reason.Trim(),
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(ct);

        // Student C – M2: notify the medic via FCM push + SignalR
        await _notifier.NotifyRejectedAsync(profile.UserId, reason.Trim());

        TempData["Success"] = "Medic application rejected.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> AuditLog(CancellationToken ct)
    {
        var logs = await _db.AdminAuditLogs
            .Include(a => a.AdminUser)
            .Include(a => a.MedicProfile)
                .ThenInclude(p => p.User)
            .OrderByDescending(a => a.CreatedAt)
            .Take(100)
            .ToListAsync(ct);

        return View(logs);
    }
}
