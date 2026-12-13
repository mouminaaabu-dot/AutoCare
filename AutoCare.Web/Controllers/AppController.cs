using AutoCare.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace AutoCare.Web.Controllers;

// The other controllers inherit from this class.
// It reads the logged-in user from the Session and checks who may open a page (NFR-3).
public abstract class AppController : Controller
{
    public const string SessionUserId = "UserId";
    public const string SessionName = "Name";
    public const string SessionRole = "Role";

    protected int? CurrentUserId => HttpContext.Session.GetInt32(SessionUserId);

    protected bool IsLoggedIn => CurrentUserId != null;

    protected bool IsAdmin => HttpContext.Session.GetString(SessionRole) == Roles.Admin;

    protected IActionResult RedirectToLogin()
    {
        TempData["Error"] = "Please log in first.";
        return RedirectToAction("Login", "Account");
    }

    // Sends each role to its own start page.
    protected IActionResult RedirectToHome()
    {
        if (IsAdmin)
            return RedirectToAction("Index", "Admin");

        return RedirectToAction("Index", "Vehicles");
    }

    // For the vehicle and maintenance pages: only vehicle owners may open them.
    // Returns null when the user may continue, otherwise the page to send them to.
    protected IActionResult? CheckVehicleOwner()
    {
        if (!IsLoggedIn)
            return RedirectToLogin();

        if (IsAdmin)
        {
            TempData["Error"] = "You do not have permission to open that page.";
            return RedirectToAction("Index", "Admin");
        }

        return null;
    }

    // For the admin pages: only the admin may open them.
    protected IActionResult? CheckAdmin()
    {
        if (!IsLoggedIn)
            return RedirectToLogin();

        if (!IsAdmin)
        {
            TempData["Error"] = "You do not have permission to open that page.";
            return RedirectToAction("Index", "Vehicles");
        }

        return null;
    }
}
