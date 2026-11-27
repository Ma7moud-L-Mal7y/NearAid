using NearAid.Shared.Enums;

namespace NearAid.Api.Data;

/// <summary>
/// Created when a user registers as a medic.
/// Tracks their verification status and assigned competency level.
/// 
/// Flow: User registers as Medic → MedicProfile created (Pending)
///       → uploads documents → admin approves (Approved + level) or rejects.
/// </summary>
public class MedicProfile
{
    public int    Id     { get; set; }
    public string UserId { get; set; } = string.Empty;

    public VerificationStatus Status { get; set; } = VerificationStatus.Pending;
    public MedicLevel         Level  { get; set; } = MedicLevel.None;

    public string?  RejectionReason { get; set; }
    public DateTime SubmittedAt     { get; set; } = DateTime.UtcNow;
    public DateTime? ReviewedAt     { get; set; }

    // --- Navigation properties ---
    // EF Core uses these to generate foreign keys and JOIN queries automatically.
    public ApplicationUser         User      { get; set; } = null!;
    public ICollection<MedicDocument> Documents { get; set; } = new List<MedicDocument>();
}
