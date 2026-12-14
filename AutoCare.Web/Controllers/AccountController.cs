using AutoCare.Web.Data;
using AutoCare.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace AutoCare.Web.Controllers;

// FR-1: Login, Register and Logout.
public class AccountController : AppController
{
    private readonly AppDbContext _db;

    public AccountController(AppDbContext db)
    {
        _db = db;
    }

    // "/" and "/Account" open the Login page.
    public IActionResult Index()
    {
        return RedirectToAction("Login");
    }

    [HttpGet]
    public IActionResult Login()
    {
        if (IsLoggedIn)
            return RedirectToHome();

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Login(string email, string password)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            TempData["Error"] = "Please enter your email and password.";
            return View();
        }

        email = email.Trim().ToLower();
        var user = _db.Users.FirstOrDefault(u => u.Email == email);

        // The password in the database is hashed, so we check it with BCrypt.
        if (user == null || !BCrypt.Net.BCrypt.Verify(password, user.Password))
        {
            TempData["Error"] = "Wrong email or password.";
            return View();
        }

        HttpContext.Session.SetInt32(SessionUserId, user.UserId);
        HttpContext.Session.SetString(SessionName, user.Name);
        HttpContext.Session.SetString(SessionRole, user.Role);

        return RedirectToHome();
    }

    [HttpGet]
    public IActionResult Register()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Register(string name, string email, string password)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            TempData["Error"] = "Please fill in all fields.";
            return View();
        }

        email = email.Trim().ToLower();

        if (password.Length < 4)
        {
            TempData["Error"] = "Password must be at least 4 characters.";
            return View();
        }

        if (_db.Users.Any(u => u.Email == email))
        {
            TempData["Error"] = "This email is already registered.";
            return View();
        }

        // New accounts are always normal users. The admin account comes from SeedData.
        var user = new User
        {
            Name = name.Trim(),
            Email = email,
            Password = BCrypt.Net.BCrypt.HashPassword(password),
            Role = Roles.User,
        };
        _db.Users.Add(user);
        _db.SaveChanges();

        TempData["Success"] = "Account created. You can log in now.";
        return RedirectToAction("Login");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        return RedirectToAction("Login");
    }
}
