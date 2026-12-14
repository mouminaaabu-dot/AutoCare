using Microsoft.AspNetCore.Mvc;

namespace AutoCare.Web.Controllers;

// Only used for the error page. The app starts at Account/Login.
public class HomeController : Controller
{
    public IActionResult Error()
    {
        return View();
    }
}
