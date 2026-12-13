namespace AutoCare.Web.Models;

// A maintenance rule managed by the admin, e.g. "Oil change every 5000 km or 3 months".
public class ServiceType
{
    public int TypeId { get; set; }
    public string TypeName { get; set; } = "";
    public int IntervalKm { get; set; }
    public int IntervalMonths { get; set; }

    public List<MaintenanceRecord> Records { get; set; } = new();
}
