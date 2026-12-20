using AutoCare.Web.Data;
using AutoCare.Web.Models;
using AutoCare.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoCare.Web.Controllers;

// FR-5: the admin sees a report of all vehicles and manages the service types.
public class AdminController : AppController
{
    private readonly AppDbContext _db;

    public AdminController(AppDbContext db)
    {
        _db = db;
    }

    // The admin dashboard: the report and the list of service types.
    [HttpGet]
    public IActionResult Index()
    {
        var denied = CheckAdmin();
        if (denied != null)
            return denied;

        var vehicles = _db.Vehicles
            .Include(v => v.User)
            .Include(v => v.Records)
            .ThenInclude(r => r.ServiceType)
            .OrderBy(v => v.PlateNumber)
            .ToList();

        // FR-5: the services that are late or due soon.
        ViewBag.DueServices = MaintenanceHelper.GetDueServices(vehicles, MaintenanceHelper.Today());
        ViewBag.Types = _db.ServiceTypes.OrderBy(t => t.TypeName).ToList();
        return View(vehicles);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult AddType(string typeName, int intervalKm, int intervalMonths)
    {
        var denied = CheckAdmin();
        if (denied != null)
            return denied;

        string? error = ValidateType(typeName, intervalKm, intervalMonths, 0);
        if (error != null)
        {
            TempData["Error"] = error;
            return RedirectToAction("Index");
        }

        var type = new ServiceType
        {
            TypeName = typeName.Trim(),
            IntervalKm = intervalKm,
            IntervalMonths = intervalMonths,
        };
        _db.ServiceTypes.Add(type);
        _db.SaveChanges();

        TempData["Success"] = "Service type added successfully.";
        return RedirectToAction("Index");
    }

    [HttpGet]
    public IActionResult EditType(int id)
    {
        var denied = CheckAdmin();
        if (denied != null)
            return denied;

        var type = _db.ServiceTypes.Find(id);
        if (type == null)
            return TypeNotFound();

        return View(type);
    }

    // Changing the intervals only affects new records.
    // Old records keep the due date that was calculated when they were added.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult EditType(int id, string typeName, int intervalKm, int intervalMonths)
    {
        var denied = CheckAdmin();
        if (denied != null)
            return denied;

        var type = _db.ServiceTypes.Find(id);
        if (type == null)
            return TypeNotFound();

        string? error = ValidateType(typeName, intervalKm, intervalMonths, id);
        if (error != null)
        {
            TempData["Error"] = error;
            return View(type);
        }

        type.TypeName = typeName.Trim();
        type.IntervalKm = intervalKm;
        type.IntervalMonths = intervalMonths;
        _db.SaveChanges();

        TempData["Success"] = "Service type updated successfully.";
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteType(int id)
    {
        var denied = CheckAdmin();
        if (denied != null)
            return denied;

        var type = _db.ServiceTypes.Find(id);
        if (type == null)
            return TypeNotFound();

        // A type that is used in maintenance records cannot be deleted, or the history would be lost.
        if (_db.MaintenanceRecords.Any(r => r.TypeId == id))
        {
            TempData["Error"] = "Cannot delete " + type.TypeName + ": it is used in maintenance records.";
            return RedirectToAction("Index");
        }

        _db.ServiceTypes.Remove(type);
        _db.SaveChanges();

        TempData["Success"] = "Service type deleted successfully.";
        return RedirectToAction("Index");
    }

    // Returns an error message, or null when everything is OK.
    // id is the type being edited (0 when adding a new one), so it is not counted as a duplicate.
    private string? ValidateType(string typeName, int intervalKm, int intervalMonths, int id)
    {
        if (string.IsNullOrWhiteSpace(typeName))
            return "Service name is required.";
        if (intervalKm <= 0 || intervalMonths <= 0)
            return "Intervals must be greater than 0.";

        string name = typeName.Trim().ToLower();
        if (_db.ServiceTypes.Any(t => t.TypeName.ToLower() == name && t.TypeId != id))
            return "A service type with this name already exists.";

        return null;
    }

    private IActionResult TypeNotFound()
    {
        TempData["Error"] = "Service type not found.";
        return RedirectToAction("Index");
    }
}
