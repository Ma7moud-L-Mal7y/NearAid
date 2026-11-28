namespace NearAid.Shared.Enums;

/// <summary>
/// The competency level assigned by an admin when approving a medic.
/// Determines what kind of assistance they can provide.
/// </summary>
public enum MedicLevel
{
    None,        // Not yet assigned (pending or rejected)
    FirstAider,  // Basic first-aid certified
    Nurse,       // Nursing qualification
    Doctor       // Medical doctor
}
