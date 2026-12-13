namespace AutoCare.Web.Models;

public class User
{
    public int UserId { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";

    // Stores the BCrypt hash, never the plain password (NFR-3).
    public string Password { get; set; } = "";

    // "Admin" or "User" (see Roles).
    public string Role { get; set; } = Roles.User;

    public List<Vehicle> Vehicles { get; set; } = new();
}

public static class Roles
{
    public const string Admin = "Admin";
    public const string User = "User";
}
