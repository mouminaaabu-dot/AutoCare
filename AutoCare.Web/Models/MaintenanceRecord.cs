namespace AutoCare.Web.Models;

// A service that was actually done on a vehicle.
public class MaintenanceRecord
{
    public int RecordId { get; set; }
    public int VehicleId { get; set; }
    public int TypeId { get; set; }
    public DateOnly ServiceDate { get; set; }
    public int KmAtService { get; set; }
    public decimal Cost { get; set; }

    // Calculated when the record is saved: KmAtService + IntervalKm and ServiceDate + IntervalMonths.
    public int NextDueKm { get; set; }
    public DateOnly NextDueDate { get; set; }

    public Vehicle? Vehicle { get; set; }
    public ServiceType? ServiceType { get; set; }
}
