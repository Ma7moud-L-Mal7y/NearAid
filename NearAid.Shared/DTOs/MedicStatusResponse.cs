using NearAid.Shared.Enums;

namespace NearAid.Shared.DTOs;

/// <summary>
/// Returned by GET /api/medic/status so the client can show the medic
/// whether their application is Pending, Approved (with level), or Rejected (with reason).
/// </summary>
public class MedicStatusResponse
{
    public VerificationStatus Status          { get; set; }
    public MedicLevel         AssignedLevel   { get; set; }
    public string?            RejectionReason { get; set; }
    public DateTime           SubmittedAt     { get; set; }
    public DateTime?          ReviewedAt      { get; set; }
    public int                DocumentCount   { get; set; }
}
