namespace NearAid.Api.Services;

/// <summary>
/// Saves and retrieves uploaded medic verification documents outside the repository.
/// </summary>
public class DocumentStorageService
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".jpg", ".jpeg", ".png"
    };

    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "application/pdf", "image/jpeg", "image/png"
    };

    public const long MaxFileSizeBytes = 10 * 1024 * 1024; // 10 MB

    private readonly string _uploadsRoot;

    public DocumentStorageService(IConfiguration config)
    {
        var configured = config["Storage:UploadsPath"];
        _uploadsRoot = string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NearAid", "uploads")
            : configured;
    }

    public static (bool IsValid, string? Error) ValidateFile(IFormFile? file)
    {
        if (file is null || file.Length == 0)
            return (false, "A non-empty file is required.");

        if (file.Length > MaxFileSizeBytes)
            return (false, $"File exceeds the {MaxFileSizeBytes / (1024 * 1024)} MB limit.");

        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrEmpty(ext) || !AllowedExtensions.Contains(ext))
            return (false, "Only .pdf, .jpg, .jpeg, and .png files are allowed.");

        if (!AllowedContentTypes.Contains(file.ContentType))
            return (false, "Unsupported content type. Allowed: application/pdf, image/jpeg, image/png.");

        return (true, null);
    }

    public async Task<string> SaveAsync(IFormFile file, CancellationToken ct = default)
    {
        Directory.CreateDirectory(_uploadsRoot);

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var storedFileName = $"{Guid.NewGuid():N}{ext}";
        var fullPath = GetSafePath(storedFileName);

        await using var stream = File.Create(fullPath);
        await file.CopyToAsync(stream, ct);

        return storedFileName;
    }

    public Stream? OpenRead(string storedFileName)
    {
        var fullPath = GetSafePath(storedFileName);
        return File.Exists(fullPath) ? File.OpenRead(fullPath) : null;
    }

    private string GetSafePath(string storedFileName)
    {
        var fileNameOnly = Path.GetFileName(storedFileName);
        var fullPath = Path.GetFullPath(Path.Combine(_uploadsRoot, fileNameOnly));
        var rootFull = Path.GetFullPath(_uploadsRoot);

        if (!fullPath.StartsWith(rootFull, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Invalid file path.");

        return fullPath;
    }
}
