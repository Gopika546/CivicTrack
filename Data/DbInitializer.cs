
using CivicTrack.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CivicTrack.Data
{
    public static class DbInitializer
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var roleManager = scope.ServiceProvider
                .GetRequiredService<RoleManager<IdentityRole>>();

            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var configuration = scope.ServiceProvider
                .GetRequiredService<IConfiguration>();

            await db.Database.MigrateAsync();

            // Create roles
            string[] roles = { "Admin", "Citizen", "Worker" };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    var result = await roleManager.CreateAsync(
                        new IdentityRole(role)
                    );

                    if (!result.Succeeded)
                    {
                        throw new InvalidOperationException(
                            $"Could not create role: {role}"
                        );
                    }
                }
            }

            // Seed categories
            if (!await db.Categories.AnyAsync())
            {
                var categories = new List<Category>
                {
                    new Category
                    {
                        CategoryName = "Road Damage",
                        Description = "Damaged roads and potholes"
                    },
                    new Category
                    {
                        CategoryName = "Water Leakage",
                        Description = "Water pipe leakage issues"
                    },
                    new Category
                    {
                        CategoryName = "Garbage Overflow",
                        Description = "Garbage collection problems"
                    },
                    new Category
                    {
                        CategoryName = "Street Light Failure",
                        Description = "Non-working street lights"
                    },
                    new Category
                    {
                        CategoryName = "Drainage Problem",
                        Description = "Drainage and sewage issues"
                    }
                };

                await db.Categories.AddRangeAsync(categories);
                await db.SaveChangesAsync();
            }

            // Seed initial Admin account
            var adminEmail = configuration["InitialAdmin:Email"];
            var adminPassword = configuration["InitialAdmin:Password"];

            if (!string.IsNullOrWhiteSpace(adminEmail) &&
                !string.IsNullOrWhiteSpace(adminPassword))
            {
                var admin = await userManager.FindByEmailAsync(adminEmail);

                if (admin == null)
                {
                    admin = new ApplicationUser
                    {
                        FullName = configuration["InitialAdmin:FullName"]
                            ?? "CivicTrack Administrator",

                        UserName = adminEmail,
                        Email = adminEmail,

                        PhoneNumber = configuration["InitialAdmin:PhoneNumber"],
                        Address = configuration["InitialAdmin:Address"],

                        EmailConfirmed = true,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    };

                    var createResult = await userManager.CreateAsync(
                        admin,
                        adminPassword
                    );

                    if (!createResult.Succeeded)
                    {
                        var errors = string.Join(
                            ", ",
                            createResult.Errors.Select(e => e.Description)
                        );

                        throw new InvalidOperationException(
                            $"Admin creation failed: {errors}"
                        );
                    }
                }

                if (!await userManager.IsInRoleAsync(admin, "Admin"))
                {
                    var roleResult = await userManager.AddToRoleAsync(
                        admin,
                        "Admin"
                    );

                    if (!roleResult.Succeeded)
                    {
                        throw new InvalidOperationException(
                            "Could not assign Admin role."
                        );
                    }
                }
            }
        }
    }
}
