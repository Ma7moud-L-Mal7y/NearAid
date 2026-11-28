namespace NearAid.Api.Data;

/// <summary>
/// Records every admin decision on medic verification for accountability.
/// Any time an admin approves or rejects a medic, a row is inserted here.
/// This is append-only — rows are never updated or deleted.
/// </summary>
public class AdminAuditLog
{
    public int    Id             { get; set; }
    public string AdminUserId   { get; set; } = string.Empty;
    public int    MedicProfileId { get; set; }

    /// <summary>"Approved" or "Rejected".</summary>
    public string Action { get; set; } = string.Empty;

    /// <summary>Level assigned if approved (e.g. "Doctor"), null if rejected.</summary>
    public string? AssignedLevel { get; set; }

    /// <summary>Optional notes the admin wrote (e.g. rejection reason).</summary>
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // --- Navigation ---
    public ApplicationUser AdminUser    { get; set; } = null!;
    public MedicProfile    MedicProfile { get; set; } = null!;
}
