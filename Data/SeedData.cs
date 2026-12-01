using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Registration.Web.Domain;

namespace Registration.Web.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration config)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();

        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();

        string[] roles = ["Admin", "Organizer", "Volunteer", "Participant"];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        var adminEmail = config["Seed:AdminEmail"] ?? "admin@local";
        var adminPassword = config["Seed:AdminPassword"] ?? "Admin123!";

        var admin = await userManager.FindByEmailAsync(adminEmail);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                FullName = "Administrator"
            };
            var result = await userManager.CreateAsync(admin, adminPassword);
            if (result.Succeeded)
                await userManager.AddToRoleAsync(admin, "Admin");
        }

        if (!await db.Events.AnyAsync())
        {
            var ev = new Event
            {
                Title = "Demo Conference 2026",
                StartDateTime = DateTime.UtcNow.AddMonths(1),
                Location = "Main Hall",
                Type = "Conference",
                Capacity = 200,
                EditDeadline = DateTime.UtcNow.AddDays(25),
                Categories =
                [
                    new Category { Name = "Speaker", SeatLimit = 20 },
                    new Category { Name = "Guest", SeatLimit = 100 }
                ],
                Questions =
                [
                    new EventQuestion { Text = "Dietary requirements", Type = QuestionType.Text, IsRequired = false },
                    new EventQuestion { Text = "Need parking?", Type = QuestionType.Bool, IsRequired = true },
                    new EventQuestion { Text = "T-shirt size", Type = QuestionType.Choice, Choices = "S,M,L,XL", IsRequired = false }
                ]
            };
            db.Events.Add(ev);
            await db.SaveChangesAsync();
        }
    }
}
