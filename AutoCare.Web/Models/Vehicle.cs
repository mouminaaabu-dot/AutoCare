namespace AutoCare.Web.Models;

public class Vehicle
{
    public int VehicleId { get; set; }
    public int UserId { get; set; }
    public string PlateNumber { get; set; } = "";
    public string Model { get; set; } = "";
    public int? Year { get; set; }

    // The odometer reading. It can only go up (FR-4).
    public int CurrentKm { get; set; }

    public User? User { get; set; }
    public List<MaintenanceRecord> Records { get; set; } = new();
}
