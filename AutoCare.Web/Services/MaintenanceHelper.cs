using AutoCare.Web.Models;

namespace AutoCare.Web.Services;

// The business rules of AutoCare. There is no database here, so it is easy to test.
public static class MaintenanceHelper
{
    public const string Ok = "OK";
    public const string DueSoon = "Due soon";
    public const string Late = "Late";
    public const string NoRecords = "No records";

    // The next service is due after IntervalKm or after IntervalMonths.
    // Example: oil change (5000 km, 3 months) at 85,000 km -> next at 90,000 km or 3 months later.
    public static (int NextDueKm, DateOnly NextDueDate) GetNextDue(int kmAtService, DateOnly serviceDate, ServiceType type)
    {
        int nextKm = kmAtService + type.IntervalKm;
        DateOnly nextDate = serviceDate.AddMonths(type.IntervalMonths);
        return (nextKm, nextDate);
    }

    // NFR-5:
    // Late     = the car reached the due km, or the due date has passed.
    // Due soon = less than 500 km or less than 7 days are left.
    // OK       = anything else.
    public static string GetStatus(int currentKm, int nextDueKm, DateOnly nextDueDate, DateOnly today)
    {
        int kmLeft = nextDueKm - currentKm;
        int daysLeft = nextDueDate.DayNumber - today.DayNumber;

        if (kmLeft <= 0 || daysLeft < 0)
            return Late;

        if (kmLeft < 500 || daysLeft < 7)
            return DueSoon;

        return Ok;
    }

    // The status of a whole vehicle = the worst status of its records.
    // An old record does not count when there is a newer record of the same service type
    // (after a new oil change, the old oil change is not late any more).
    // vehicle.Records must be loaded with .Include(v => v.Records).
    public static string GetVehicleStatus(Vehicle vehicle, DateOnly today)
    {
        if (vehicle.Records.Count == 0)
            return NoRecords;

        string result = Ok;

        foreach (var record in vehicle.Records)
        {
            bool hasNewerRecord = vehicle.Records.Any(r => r.TypeId == record.TypeId && r.ServiceDate > record.ServiceDate);
            if (hasNewerRecord)
                continue;

            string status = GetStatus(vehicle.CurrentKm, record.NextDueKm, record.NextDueDate, today);
            if (status == Late)
                return Late;
            if (status == DueSoon)
                result = DueSoon;
        }

        return result;
    }

    // The last record of each service type (older records of the same type are replaced by it).
    public static List<MaintenanceRecord> GetLatestRecords(Vehicle vehicle)
    {
        var latest = new List<MaintenanceRecord>();

        foreach (var record in vehicle.Records)
        {
            bool hasNewerRecord = vehicle.Records.Any(r => r.TypeId == record.TypeId && r.ServiceDate > record.ServiceDate);
            if (!hasNewerRecord)
                latest.Add(record);
        }

        return latest;
    }

    // NFR-5: the next service of a vehicle = the most urgent of the latest records
    // (Late first, then Due soon, then OK; the nearest due date first inside each group).
    // Returns null when the vehicle has no records.
    public static MaintenanceRecord? GetNextService(Vehicle vehicle, DateOnly today)
    {
        return GetLatestRecords(vehicle)
            .OrderBy(r => StatusOrder(GetStatus(vehicle.CurrentKm, r.NextDueKm, r.NextDueDate, today)))
            .ThenBy(r => r.NextDueDate)
            .FirstOrDefault();
    }

    // Late = 0, Due soon = 1, OK = 2 (used for sorting).
    private static int StatusOrder(string status)
    {
        if (status == Late) return 0;
        if (status == DueSoon) return 1;
        return 2;
    }

    // FR-5: the services that are Late or Due soon, for the admin list.
    // The vehicles must be loaded with .Include(v => v.Records).
    public static List<DueService> GetDueServices(List<Vehicle> vehicles, DateOnly today)
    {
        var list = new List<DueService>();

        foreach (var vehicle in vehicles)
        {
            foreach (var record in GetLatestRecords(vehicle))
            {
                string status = GetStatus(vehicle.CurrentKm, record.NextDueKm, record.NextDueDate, today);
                if (status == Late || status == DueSoon)
                    list.Add(new DueService { Vehicle = vehicle, Record = record, Status = status });
            }
        }

        // Late first, then by due date.
        return list
            .OrderBy(d => StatusOrder(d.Status))
            .ThenBy(d => d.Record.NextDueDate)
            .ToList();
    }

    public static DateOnly Today()
    {
        return DateOnly.FromDateTime(DateTime.Today);
    }
}

// One row in the admin list of services that need attention.
public class DueService
{
    public Vehicle Vehicle { get; set; } = null!;
    public MaintenanceRecord Record { get; set; } = null!;
    public string Status { get; set; } = "";
}
