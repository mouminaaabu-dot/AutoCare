using AutoCare.Web.Data;
using AutoCare.Web.Models;
using AutoCare.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoCare.Web.Controllers;

// FR-3: add a maintenance record. FR-4: edit a maintenance record.
public class MaintenanceController : AppController
{
    private readonly AppDbContext _db;

    public MaintenanceController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public IActionResult Create(int vehicleId)
    {
        var denied = CheckVehicleOwner();
        if (denied != null)
            return denied;

        var vehicle = FindMyVehicle(vehicleId);
        if (vehicle == null)
            return VehicleNotFound();

        ViewBag.Vehicle = vehicle;
        ViewBag.Types = _db.ServiceTypes.ToList();

        var record = new MaintenanceRecord
        {
            VehicleId = vehicle.VehicleId,
            ServiceDate = MaintenanceHelper.Today(),
            KmAtService = vehicle.CurrentKm,
        };
        return View(record);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(MaintenanceRecord record)
    {
        var denied = CheckVehicleOwner();
        if (denied != null)
            return denied;

        var vehicle = FindMyVehicle(record.VehicleId);
        if (vehicle == null)
            return VehicleNotFound();

        var type = _db.ServiceTypes.Find(record.TypeId);
        string? error = Validate(record, type);
        if (error != null)
        {
            TempData["Error"] = error;
            ViewBag.Vehicle = vehicle;
            ViewBag.Types = _db.ServiceTypes.ToList();
            return View(record);
        }

        // Calculate when the next service is due (see MaintenanceHelper).
        var (nextKm, nextDate) = MaintenanceHelper.GetNextDue(record.KmAtService, record.ServiceDate, type!);
        record.NextDueKm = nextKm;
        record.NextDueDate = nextDate;
        _db.MaintenanceRecords.Add(record);

        // A service at a higher km means the car has driven more, so we update the mileage.
        if (record.KmAtService > vehicle.CurrentKm)
            vehicle.CurrentKm = record.KmAtService;

        _db.SaveChanges();

        TempData["Success"] = "Maintenance record added. Next " + type!.TypeName + " at " + nextKm + " km or on " + nextDate.ToString("yyyy-MM-dd") + ".";
        return RedirectToAction("History", "Vehicles", new { id = vehicle.VehicleId });
    }

    [HttpGet]
    public IActionResult Edit(int id)
    {
        var denied = CheckVehicleOwner();
        if (denied != null)
            return denied;

        var record = FindMyRecord(id);
        if (record == null)
            return VehicleNotFound();

        ViewBag.Vehicle = record.Vehicle;
        ViewBag.Types = _db.ServiceTypes.ToList();
        return View(record);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, MaintenanceRecord input)
    {
        var denied = CheckVehicleOwner();
        if (denied != null)
            return denied;

        var record = FindMyRecord(id);
        if (record == null)
            return VehicleNotFound();

        var type = _db.ServiceTypes.Find(input.TypeId);
        string? error = Validate(input, type);
        if (error != null)
        {
            TempData["Error"] = error;
            input.RecordId = record.RecordId;
            ViewBag.Vehicle = record.Vehicle;
            ViewBag.Types = _db.ServiceTypes.ToList();
            return View(input);
        }

        record.TypeId = input.TypeId;
        record.ServiceDate = input.ServiceDate;
        record.KmAtService = input.KmAtService;
        record.Cost = input.Cost;

        // The values changed, so calculate the next due km and date again.
        var (nextKm, nextDate) = MaintenanceHelper.GetNextDue(record.KmAtService, record.ServiceDate, type!);
        record.NextDueKm = nextKm;
        record.NextDueDate = nextDate;

        if (record.KmAtService > record.Vehicle!.CurrentKm)
            record.Vehicle.CurrentKm = record.KmAtService;

        _db.SaveChanges();

        TempData["Success"] = "Maintenance record updated successfully.";
        return RedirectToAction("History", "Vehicles", new { id = record.VehicleId });
    }

    // Returns an error message, or null when everything is OK.
    private string? Validate(MaintenanceRecord record, ServiceType? type)
    {
        if (type == null)
            return "Please choose a service type.";
        if (record.KmAtService < 0)
            return "Mileage cannot be negative.";
        if (record.Cost < 0)
            return "Cost cannot be negative.";
        if (record.ServiceDate > MaintenanceHelper.Today())
            return "Service date cannot be in the future.";
        return null;
    }

    // Only the owner of the vehicle may add or edit its records.
    private Vehicle? FindMyVehicle(int vehicleId)
    {
        return _db.Vehicles.FirstOrDefault(v => v.VehicleId == vehicleId && v.UserId == CurrentUserId);
    }

    private MaintenanceRecord? FindMyRecord(int recordId)
    {
        return _db.MaintenanceRecords
            .Include(r => r.Vehicle)
            .FirstOrDefault(r => r.RecordId == recordId && r.Vehicle!.UserId == CurrentUserId);
    }

    private IActionResult VehicleNotFound()
    {
        TempData["Error"] = "Vehicle not found.";
        return RedirectToAction("Index", "Vehicles");
    }
}
