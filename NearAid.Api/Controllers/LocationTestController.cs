using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

[ApiController]
[Route("api/test")]
public class LocationTestController : ControllerBase
{
    private readonly AppDbContext _db;
    public LocationTestController(AppDbContext db) => _db = db;

    // Temporary: inserts 3 sample medics (longitude first, then latitude)
    [HttpGet("seed")]
    public async Task<IActionResult> Seed()
    {
        _db.MedicLocations.AddRange(
            new MedicLocation { Location = new Point(31.2357, 30.0444) { SRID = 4326 }, RecordedAt = DateTime.UtcNow }, // at the emergency
            new MedicLocation { Location = new Point(31.2380, 30.0450) { SRID = 4326 }, RecordedAt = DateTime.UtcNow }, // about 230 m away
            new MedicLocation { Location = new Point(31.3000, 30.1000) { SRID = 4326 }, RecordedAt = DateTime.UtcNow }  // about 10 km away
        );
        await _db.SaveChangesAsync();
        return Ok("Seeded 3 medics");
    }

    // Finds medics within a radius (in meters) of a point
    [HttpGet("nearby")]
    public async Task<IActionResult> Nearby(double lat = 30.0444, double lon = 31.2357, double meters = 500)
    {
        var emergency = new Point(lon, lat) { SRID = 4326 };
        var found = await _db.MedicLocations
            .Where(m => m.Location.IsWithinDistance(emergency, meters))
            .ToListAsync();
        return Ok(found.Select(m => new { m.Id, Lat = m.Location.Y, Lon = m.Location.X, m.RecordedAt }));
    }
}