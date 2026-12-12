namespace NearAid.Api.Data;

public enum AlertRecipientResponse
{
    Pending,
    Accepted,
    Declined,
    Released
}

/// <summary>
/// Tracks which medics were notified for an emergency alert so we avoid duplicate
/// notifications during radius expansion and can release other medics on first-accept-wins.
/// </summary>
public class AlertRecipient
{
    public int Id { get; set; }
    public int AlertId { get; set; }
    public string MedicUserId { get; set; } = string.Empty;
    public int SearchStep { get; set; }
    public double DistanceMeters { get; set; }
    public DateTime NotifiedAt { get; set; } = DateTime.UtcNow;
    public AlertRecipientResponse Response { get; set; } = AlertRecipientResponse.Pending;
    public DateTime? RespondedAt { get; set; }

    public EmergencyAlert Alert { get; set; } = null!;
    public ApplicationUser MedicUser { get; set; } = null!;
}
