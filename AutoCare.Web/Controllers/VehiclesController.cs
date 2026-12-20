using AutoCare.Web.Data;
using AutoCare.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoCare.Web.Controllers;

// FR-2: search and history. FR-3: add a vehicle. FR-4: update the mileage.
public class VehiclesController : AppController
{
    private readonly AppDbContext _db;

    public VehiclesController(AppDbContext db)
    {
        _db = db;
    }

    // My Vehicles: only the vehicles of the logged-in user.
    [HttpGet]
    public IActionResult Index(string? search)
    {
        var denied = CheckVehicleOwner();
        if (denied != null)
            return denied;

        var vehicles = _db.Vehicles
            .Include(v => v.Records)
            .ThenInclude(r => r.ServiceType)
            .Where(v => v.UserId == CurrentUserId);

        // FR-2: search by part of the plate number.
        if (!string.IsNullOrWhiteSpace(search))
            vehicles = vehicles.Where(v => v.PlateNumber.Contains(search.Trim()));

        ViewBag.Search = search;
        return View(vehicles.OrderBy(v => v.PlateNumber).ToList());
    }

    // The maintenance history of one vehicle.
    // FR-2: the records can be filtered by service date (from / to).
    [HttpGet]
    public IActionResult History(int id, DateOnly? from, DateOnly? to)
    {
        var denied = CheckVehicleOwner();
        if (denied != null)
            return denied;

        var vehicle = _db.Vehicles
            .Include(v => v.Records)
            .ThenInclude(r => r.ServiceType)
            .FirstOrDefault(v => v.VehicleId == id && v.UserId == CurrentUserId);

        if (vehicle == null)
            return VehicleNotFound();

        var records = vehicle.Records.OrderByDescending(r => r.ServiceDate).ToList();

        if (from != null && to != null && from > to)
        {
            TempData["Error"] = "The From date cannot be after the To date.";
        }
        else
        {
            if (from != null)
                records = records.Where(r => r.ServiceDate >= from).ToList();
            if (to != null)
                records = records.Where(r => r.ServiceDate <= to).ToList();
        }

        ViewBag.Records = records;
        ViewBag.From = from?.ToString("yyyy-MM-dd");
        ViewBag.To = to?.ToString("yyyy-MM-dd");
        return View(vehicle);
    }

    [HttpGet]
    public IActionResult Create()
    {
        var denied = CheckVehicleOwner();
        if (denied != null)
            return denied;

        return View(new Vehicle());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(Vehicle vehicle)
    {
        var denied = CheckVehicleOwner();
        if (denied != null)
            return denied;

        if (string.IsNullOrWhiteSpace(vehicle.PlateNumber) || string.IsNullOrWhiteSpace(vehicle.Model))
        {
            TempData["Error"] = "Plate number and model are required.";
            return View(vehicle);
        }

        if (vehicle.CurrentKm < 0)
        {
            TempData["Error"] = "Mileage cannot be negative.";
            return View(vehicle);
        }

        vehicle.PlateNumber = vehicle.PlateNumber.Trim();

        // Each plate number can only be added once.
        if (_db.Vehicles.Any(v => v.PlateNumber == vehicle.PlateNumber))
        {
            TempData["Error"] = "A vehicle with plate number " + vehicle.PlateNumber + " already exists.";
            return View(vehicle);
        }

        vehicle.UserId = CurrentUserId!.Value;
        _db.Vehicles.Add(vehicle);
        _db.SaveChanges();

        TempData["Success"] = "Vehicle added successfully.";
        return RedirectToAction("Index");
    }

    [HttpGet]
    public IActionResult EditKm(int id)
    {
        var denied = CheckVehicleOwner();
        if (denied != null)
            return denied;

        var vehicle = FindMyVehicle(id);
        if (vehicle == null)
            return VehicleNotFound();

        return View(vehicle);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult EditKm(int id, int newKm)
    {
        var denied = CheckVehicleOwner();
        if (denied != null)
            return denied;

        var vehicle = FindMyVehicle(id);
        if (vehicle == null)
            return VehicleNotFound();

        // FR-4: the mileage can only go up.
        if (newKm < vehicle.CurrentKm)
        {
            TempData["Error"] = "New mileage cannot be less than the current mileage (" + vehicle.CurrentKm + " km).";
            return View(vehicle);
        }

        vehicle.CurrentKm = newKm;
        _db.SaveChanges();

        TempData["Success"] = "Mileage updated successfully.";
        return RedirectToAction("Index");
    }

    // A user can only open their own vehicles, even if they change the id in the URL.
    private Vehicle? FindMyVehicle(int id)
    {
        return _db.Vehicles.FirstOrDefault(v => v.VehicleId == id && v.UserId == CurrentUserId);
    }

    private IActionResult VehicleNotFound()
    {
        TempData["Error"] = "Vehicle not found.";
        return RedirectToAction("Index");
    }
}
