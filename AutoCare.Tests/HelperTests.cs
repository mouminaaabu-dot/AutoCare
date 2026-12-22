using AutoCare.Web.Models;
using AutoCare.Web.Services;

namespace AutoCare.Tests;

// Tests for the business rules in MaintenanceHelper. No database is needed.
public class HelperTests
{
    [Fact]
    public void TC07_OilChangeAt85000_NextDueIs90000AndThreeMonthsLater()
    {
        var oil = new ServiceType { TypeName = "Oil change", IntervalKm = 5000, IntervalMonths = 3 };

        var (nextKm, nextDate) = MaintenanceHelper.GetNextDue(85000, new DateOnly(2026, 12, 16), oil);

        Assert.Equal(90000, nextKm);
        Assert.Equal(new DateOnly(2027, 3, 16), nextDate);
    }

    [Fact]
    public void TC14_400KmLeft_IsDueSoon()
    {
        var today = new DateOnly(2026, 12, 16);

        // The car is at 89,600 km and the service is due at 90,000 km (400 km left).
        var status = MaintenanceHelper.GetStatus(89600, 90000, today.AddMonths(2), today);

        Assert.Equal(MaintenanceHelper.DueSoon, status);
    }

    [Fact]
    public void TC16_NextService_IsTheMostUrgentService()
    {
        var today = new DateOnly(2026, 12, 16);
        var oil = new ServiceType { TypeId = 1, TypeName = "Oil change" };
        var brakes = new ServiceType { TypeId = 2, TypeName = "Brakes" };
        var vehicle = new Vehicle { CurrentKm = 120000 };
        // An old oil change, replaced by a newer one (due at 123,500 km or 2027-02-01: OK).
        vehicle.Records.Add(new MaintenanceRecord { TypeId = 1, ServiceType = oil, ServiceDate = new DateOnly(2026, 6, 1), NextDueKm = 115000, NextDueDate = new DateOnly(2026, 9, 1) });
        vehicle.Records.Add(new MaintenanceRecord { TypeId = 1, ServiceType = oil, ServiceDate = new DateOnly(2026, 11, 1), NextDueKm = 123500, NextDueDate = new DateOnly(2027, 2, 1) });
        // Brakes due at 119,000 km: the car is past it, so it is Late.
        vehicle.Records.Add(new MaintenanceRecord { TypeId = 2, ServiceType = brakes, ServiceDate = new DateOnly(2025, 6, 1), NextDueKm = 119000, NextDueDate = new DateOnly(2027, 6, 1) });

        var next = MaintenanceHelper.GetNextService(vehicle, today);

        // The late brakes come first, even though the oil change has a nearer date.
        Assert.NotNull(next);
        Assert.Equal("Brakes", next.ServiceType!.TypeName);
    }
}
