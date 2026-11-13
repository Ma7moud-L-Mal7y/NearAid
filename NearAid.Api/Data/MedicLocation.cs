using NetTopologySuite.Geometries;

public class MedicLocation
{
    public int Id { get; set; }
    public Point Location { get; set; } = null!;
    public DateTime RecordedAt { get; set; }
}