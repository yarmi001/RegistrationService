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
                FullName = "Администратор"
            };
            var result = await userManager.CreateAsync(admin, adminPassword);
            if (result.Succeeded)
                await userManager.AddToRoleAsync(admin, "Admin");
        }

        if (!await db.Events.AnyAsync())
        {
            var ev = new Event
            {
                Title = "Демо-конференция 2026",
                StartDateTime = DateTime.UtcNow.AddMonths(1),
                Location = "Главный зал",
                Type = "Конференция",
                Capacity = 200,
                EditDeadline = DateTime.UtcNow.AddDays(25),
                Categories =
                [
                    new Category { Name = "Спикер", SeatLimit = 20 },
                    new Category { Name = "Гость", SeatLimit = 100 },
                    new Category { Name = "VIP", SeatLimit = 30, IsPaid = true, Price = 1500m }
                ],
                Questions =
                [
                    new EventQuestion { Text = "Особые требования к питанию", Type = QuestionType.Text, IsRequired = false },
                    new EventQuestion { Text = "Нужна парковка?", Type = QuestionType.Bool, IsRequired = true },
                    new EventQuestion { Text = "Размер футболки", Type = QuestionType.Choice, Choices = "S,M,L,XL", IsRequired = false }
                ]
            };
            db.Events.Add(ev);
            await db.SaveChangesAsync();
        }
        else
        {
            var first = await db.Events.Include(e => e.Categories).OrderBy(e => e.Id).FirstAsync();
            if (!first.Categories.Any(c => c.IsPaid))
            {
                first.Categories.Add(new Category
                {
                    Name = "VIP",
                    SeatLimit = 30,
                    IsPaid = true,
                    Price = 1500m
                });
                await db.SaveChangesAsync();
            }
        }
    }
}
