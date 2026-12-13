using AutoCare.Web.Models;
using AutoCare.Web.Services;

namespace AutoCare.Web.Data;

// Adds the demo data the first time the app runs (when the tables are empty).
public static class SeedData
{
    public static void Initialize(AppDbContext db)
    {
        if (!db.ServiceTypes.Any())
        {
            db.ServiceTypes.AddRange(
                new ServiceType { TypeName = "Oil change", IntervalKm = 5000, IntervalMonths = 3 },
                new ServiceType { TypeName = "Air filter", IntervalKm = 15000, IntervalMonths = 12 },
                new ServiceType { TypeName = "Brakes", IntervalKm = 30000, IntervalMonths = 24 });
            db.SaveChanges();
        }

        if (db.Users.Any())
            return;

        var admin = new User
        {
            Name = "Admin",
            Email = "admin@autocare.com",
            Password = BCrypt.Net.BCrypt.HashPassword("admin123"),
            Role = Roles.Admin,
        };
        var abed = new User
        {
            Name = "Abed",
            Email = "abed@autocare.com",
            Password = BCrypt.Net.BCrypt.HashPassword("1234"),
            Role = Roles.User,
        };
        db.Users.AddRange(admin, abed);
        db.SaveChanges();

        // Demo vehicles for the test cases:
        //  12-34567 at 85000 km with no records (TC-03, TC-06, TC-07, TC-08, TC-09)
        //  56-78901 with an oil change due in 400 km (TC-14: Due soon)
        //  78-12345 with brakes past their due km (Late)
        var oil = db.ServiceTypes.First(t => t.TypeName == "Oil change");
        var airFilter = db.ServiceTypes.First(t => t.TypeName == "Air filter");
        var brakes = db.ServiceTypes.First(t => t.TypeName == "Brakes");
        var today = MaintenanceHelper.Today();

        var corolla = new Vehicle { UserId = abed.UserId, PlateNumber = "12-34567", Model = "Toyota Corolla", Year = 2018, CurrentKm = 85000 };
        var elantra = new Vehicle { UserId = abed.UserId, PlateNumber = "56-78901", Model = "Hyundai Elantra", Year = 2020, CurrentKm = 42000 };
        var rio = new Vehicle { UserId = abed.UserId, PlateNumber = "78-12345", Model = "Kia Rio", Year = 2016, CurrentKm = 120000 };
        db.Vehicles.AddRange(corolla, elantra, rio);
        db.SaveChanges();

        db.MaintenanceRecords.AddRange(
            NewRecord(elantra, oil, today.AddMonths(-1), 37400, 25m),
            NewRecord(elantra, airFilter, today.AddMonths(-4), 35000, 15m),
            NewRecord(rio, oil, today.AddDays(-20), 118500, 25m),
            NewRecord(rio, brakes, today.AddMonths(-18), 89000, 120m));
        db.SaveChanges();
    }

    private static MaintenanceRecord NewRecord(Vehicle vehicle, ServiceType type, DateOnly date, int km, decimal cost)
    {
        var (nextKm, nextDate) = MaintenanceHelper.GetNextDue(km, date, type);
        return new MaintenanceRecord
        {
            VehicleId = vehicle.VehicleId,
            TypeId = type.TypeId,
            ServiceDate = date,
            KmAtService = km,
            Cost = cost,
            NextDueKm = nextKm,
            NextDueDate = nextDate,
        };
    }
}
