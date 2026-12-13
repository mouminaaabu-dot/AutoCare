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

    public static DateOnly Today()
    {
        return DateOnly.FromDateTime(DateTime.Today);
    }
}
