namespace NearAid.Shared.Enums;

/// <summary>
/// Tracks where a medic is in the admin verification process.
/// When a medic submits documents → Pending.
/// An admin reviews them → Approved or Rejected.
/// </summary>
public enum VerificationStatus
{
    Pending,
    Approved,
    Rejected
}
