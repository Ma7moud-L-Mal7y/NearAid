namespace NearAid.Api.Data;

/// <summary>
/// A file uploaded by a medic to prove their qualifications
/// (e.g. medical license PDF, first-aid certificate image).
///
/// The actual file is stored on disk outside the repo (never committed).
/// This record tracks the metadata so the admin can retrieve and view it.
/// </summary>
public class MedicDocument
{
    public int    Id             { get; set; }
    public int    MedicProfileId { get; set; }

    /// <summary>Original file name the user uploaded (e.g. "license.pdf").</summary>
    public string OriginalFileName { get; set; } = string.Empty;

    /// <summary>Unique name we saved it as on disk (e.g. "a3f1b2c4.pdf") to avoid collisions.</summary>
    public string StoredFileName   { get; set; } = string.Empty;

    /// <summary>MIME type (e.g. "application/pdf", "image/jpeg").</summary>
    public string ContentType { get; set; } = string.Empty;

    public long     SizeBytes  { get; set; }
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

    // --- Navigation ---
    public MedicProfile MedicProfile { get; set; } = null!;
}
