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
}
