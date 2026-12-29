using HRAEducationPortal.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HRAEducationPortal.Data;

public static class IdentitySeed
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var roles = new[] { "Admin", "Teacher", "Student" };
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole<Guid>(role));
            }
        }

        if (!await userManager.Users.AnyAsync(x => x.UserName == "admin"))
        {
            var admin = new AppUser
            {
                FullName = "System Admin",
                UserName = "admin",
                Email = "admin@hra.local",
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(admin, "Admin123!");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(admin, "Admin");
            }
        }

        // Create test teacher account
        if (!await userManager.Users.AnyAsync(x => x.UserName == "teacher"))
        {
            var teacher = new AppUser
            {
                FullName = "Test Teacher",
                UserName = "teacher",
                Email = "teacher@hra.local",
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(teacher, "Teacher123!");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(teacher, "Teacher");
            }
        }

        // Create test student account
        if (!await userManager.Users.AnyAsync(x => x.UserName == "student"))
        {
            var student = new AppUser
            {
                FullName = "Test Student",
                UserName = "student",
                Email = "student@hra.local",
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(student, "Student123!");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(student, "Student");
            }
        }
    }
}
