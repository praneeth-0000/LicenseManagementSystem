using LicenseManagementSystem.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace LicenseManagementSystem.Api.Data;

public static class SeedData
{
    public static async Task SeedAsync(ApplicationDbContext db)
    {
        if (await db.Users.AnyAsync(u => u.Role == "admin"))
            return;
        var admin = new User
        {
            Email = "admin@libms.com",
            PasswordHash = "India@123", // stored plain per requirement; other users are hashed
            Role = "admin"
        };
        db.Users.Add(admin);
        await db.SaveChangesAsync();
    }
}
