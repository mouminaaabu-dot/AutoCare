using System.Diagnostics.CodeAnalysis;
using AutoCare.Web.Controllers;
using AutoCare.Web.Data;
using AutoCare.Web.Models;
using AutoCare.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;

namespace AutoCare.Tests;

// One test for each Test Case (TC-01 to TC-18, TC-07, TC-14 and TC-16 are in HelperTests).
// We call the controllers directly, with an in-memory database instead of PostgreSQL.
public class ControllerTests
{
    private readonly AppDbContext _db;
    private readonly User _admin;
    private readonly User _abed;

    // Runs before every test: a new empty database, filled by SeedData.
    public ControllerTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db = new AppDbContext(options);
        SeedData.Initialize(_db);

        _admin = _db.Users.Single(u => u.Email == "admin@autocare.com");
        _abed = _db.Users.Single(u => u.Email == "abed@autocare.com");
    }

    [Fact]
    public void TC01_AdminLogin_GoesToAdminDashboard()
    {
        var controller = Setup(new AccountController(_db), null);

        var result = controller.Login("admin@autocare.com", "admin123");

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Admin", redirect.ControllerName);
    }

    [Fact]
    public void TC02_WrongPassword_IsRejected()
    {
        var controller = Setup(new AccountController(_db), null);

        var result = controller.Login("admin@autocare.com", "wrong");

        Assert.IsType<ViewResult>(result);
        Assert.Equal("Wrong email or password.", controller.TempData["Error"]);
    }

    [Fact]
    public void TC03_SearchByPartOfPlate_FindsTheVehicle()
    {
        var controller = Setup(new VehiclesController(_db), _abed);

        var result = (ViewResult)controller.Index("12-34");

        var vehicles = (List<Vehicle>)result.Model!;
        Assert.Single(vehicles);
        Assert.Equal("12-34567", vehicles[0].PlateNumber);
    }

    [Fact]
    public void TC04_AddValidVehicle_Succeeds()
    {
        var controller = Setup(new VehiclesController(_db), _abed);

        controller.Create(new Vehicle { PlateNumber = "99-11111", Model = "Honda Civic", Year = 2021, CurrentKm = 30000 });

        Assert.Equal("Vehicle added successfully.", controller.TempData["Success"]);
        Assert.True(_db.Vehicles.Any(v => v.PlateNumber == "99-11111"));
    }

    [Fact]
    public void TC05_NegativeMileage_IsRejected()
    {
        var controller = Setup(new VehiclesController(_db), _abed);

        controller.Create(new Vehicle { PlateNumber = "99-22222", Model = "Honda Civic", CurrentKm = -5 });

        Assert.Equal("Mileage cannot be negative.", controller.TempData["Error"]);
        Assert.False(_db.Vehicles.Any(v => v.PlateNumber == "99-22222"));
    }

    [Fact]
    public void TC06_DuplicatePlate_IsRejected()
    {
        var controller = Setup(new VehiclesController(_db), _abed);

        controller.Create(new Vehicle { PlateNumber = "12-34567", Model = "Another car", CurrentKm = 100 });

        Assert.Contains("already exists", (string)controller.TempData["Error"]!);
        Assert.Equal(1, _db.Vehicles.Count(v => v.PlateNumber == "12-34567"));
    }

    [Fact]
    public void TC08_UpdateMileageUp_Succeeds()
    {
        var controller = Setup(new VehiclesController(_db), _abed);
        var corolla = GetVehicle("12-34567");   // 85,000 km

        controller.EditKm(corolla.VehicleId, 86500);

        Assert.Equal(86500, GetVehicle("12-34567").CurrentKm);
    }

    [Fact]
    public void TC09_UpdateMileageDown_IsRejected()
    {
        var controller = Setup(new VehiclesController(_db), _abed);
        var corolla = GetVehicle("12-34567");   // 85,000 km

        controller.EditKm(corolla.VehicleId, 84500);

        Assert.Contains("cannot be less than the current mileage", (string)controller.TempData["Error"]!);
        Assert.Equal(85000, GetVehicle("12-34567").CurrentKm);
    }

    [Fact]
    public void TC10_EditMaintenance_RecalculatesNextDue()
    {
        var controller = Setup(new MaintenanceController(_db), _abed);
        var oil = _db.ServiceTypes.Single(t => t.TypeName == "Oil change");
        var elantra = GetVehicle("56-78901");
        var record = _db.MaintenanceRecords.Single(r => r.VehicleId == elantra.VehicleId && r.TypeId == oil.TypeId);
        var newDate = MaintenanceHelper.Today().AddDays(-3);

        controller.Edit(record.RecordId, new MaintenanceRecord { TypeId = oil.TypeId, ServiceDate = newDate, KmAtService = 41000, Cost = 30 });

        var updated = _db.MaintenanceRecords.Single(r => r.RecordId == record.RecordId);
        Assert.Equal(46000, updated.NextDueKm);               // 41,000 + 5,000
        Assert.Equal(newDate.AddMonths(3), updated.NextDueDate);
    }

    [Fact]
    public void TC11_AdminAddsEditsAndDeletesServiceType()
    {
        var controller = Setup(new AdminController(_db), _admin);

        controller.AddType("Tires", 40000, 36);
        var tires = _db.ServiceTypes.Single(t => t.TypeName == "Tires");

        controller.EditType(tires.TypeId, "Tires", 45000, 48);
        Assert.Equal(45000, _db.ServiceTypes.Find(tires.TypeId)!.IntervalKm);

        controller.DeleteType(tires.TypeId);
        Assert.False(_db.ServiceTypes.Any(t => t.TypeName == "Tires"));
    }

    [Fact]
    public void TC12_DeleteServiceTypeInUse_IsRejected()
    {
        var controller = Setup(new AdminController(_db), _admin);
        var oil = _db.ServiceTypes.Single(t => t.TypeName == "Oil change");   // used by records

        controller.DeleteType(oil.TypeId);

        Assert.Contains("Cannot delete", (string)controller.TempData["Error"]!);
        Assert.True(_db.ServiceTypes.Any(t => t.TypeName == "Oil change"));
    }

    [Fact]
    public void TC13_NormalUserOpensAdminPage_IsSentBack()
    {
        var controller = Setup(new AdminController(_db), _abed);

        var result = controller.Index();

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Vehicles", redirect.ControllerName);
    }

    [Fact]
    public void TC15_AdminOpensMyVehicles_IsSentToDashboard()
    {
        var controller = Setup(new VehiclesController(_db), _admin);

        var result = controller.Index(null);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Admin", redirect.ControllerName);
    }

    [Fact]
    public void TC17_AdminDashboard_ListsLateAndDueSoonServices()
    {
        var controller = Setup(new AdminController(_db), _admin);

        var result = (ViewResult)controller.Index();

        // From the demo data: the brakes of 78-12345 are late and the oil change of 56-78901 is due soon.
        var dueServices = (List<DueService>)result.ViewData["DueServices"]!;
        Assert.Equal(2, dueServices.Count);
        Assert.Equal("78-12345", dueServices[0].Vehicle.PlateNumber);
        Assert.Equal(MaintenanceHelper.Late, dueServices[0].Status);
        Assert.Equal("56-78901", dueServices[1].Vehicle.PlateNumber);
        Assert.Equal(MaintenanceHelper.DueSoon, dueServices[1].Status);
    }

    [Fact]
    public void TC18_HistorySearchByDate_ShowsOnlyRecordsInRange()
    {
        var controller = Setup(new VehiclesController(_db), _abed);
        var elantra = GetVehicle("56-78901");   // oil change 1 month ago, air filter 4 months ago
        var today = MaintenanceHelper.Today();

        var result = (ViewResult)controller.History(elantra.VehicleId, today.AddMonths(-2), today);

        var records = (List<MaintenanceRecord>)result.ViewData["Records"]!;
        Assert.Single(records);
        Assert.Equal("Oil change", records[0].ServiceType!.TypeName);
    }

    // ---------- Helpers ----------

    private Vehicle GetVehicle(string plate)
    {
        return _db.Vehicles.AsNoTracking().Single(v => v.PlateNumber == plate);
    }

    // Gives the controller a Session and TempData, like a real web request.
    // If user is not null, we put the user in the Session as if they logged in.
    private static T Setup<T>(T controller, User? user) where T : Controller
    {
        var http = new DefaultHttpContext { Session = new TestSession() };
        if (user != null)
        {
            http.Session.SetInt32(AppController.SessionUserId, user.UserId);
            http.Session.SetString(AppController.SessionName, user.Name);
            http.Session.SetString(AppController.SessionRole, user.Role);
        }

        controller.ControllerContext = new ControllerContext { HttpContext = http };
        controller.TempData = new TempDataDictionary(http, new TestTempDataProvider());
        return controller;
    }

    // A fake Session that keeps its values in a Dictionary.
    private class TestSession : ISession
    {
        private readonly Dictionary<string, byte[]> _data = new();

        public bool IsAvailable => true;
        public string Id => "test";
        public IEnumerable<string> Keys => _data.Keys;

        public void Clear() => _data.Clear();
        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Remove(string key) => _data.Remove(key);
        public void Set(string key, byte[] value) => _data[key] = value;
        public bool TryGetValue(string key, [NotNullWhen(true)] out byte[]? value) => _data.TryGetValue(key, out value);
    }

    // A fake TempData store (we only read TempData inside the test).
    private class TestTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }
}
