using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PodrozeMaleIDuze.Constants;
using PodrozeMaleIDuze.Models.Entities;

namespace PodrozeMaleIDuze.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var context = services.GetRequiredService<AppDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var configuration = services.GetRequiredService<IConfiguration>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DbSeeder));

        await context.Database.MigrateAsync();
        await SeedRolesAsync(roleManager);
        await SeedAdminAsync(userManager, configuration, logger);
        await SeedCitiesAsync(context);
        await SeedCityAdminAsync(userManager, context, configuration, logger);
        await SeedPlacesAsync(context, userManager, configuration, logger);
    }

    private static async Task SeedCityAdminAsync(UserManager<ApplicationUser> userManager,
        AppDbContext context, IConfiguration configuration, ILogger logger)
    {
        var email = configuration["SeedCityAdmin:Email"];
        var password = configuration["SeedCityAdmin:Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return;

        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = "Admin",
                LastName = "Miasta",
                DateOfBirth = new DateOnly(1995, 1, 1)
            };

            var createResult = await userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                logger.LogWarning("Nie udało się utworzyć testowego admina miasta: {Errors}",
                    string.Join("; ", createResult.Errors.Select(e => e.Description)));
                return;
            }
        }

        if (!await userManager.IsInRoleAsync(user, Roles.CityAdmin))
            await userManager.AddToRoleAsync(user, Roles.CityAdmin);

        if (user.ManagedCityId is null)
        {
            var city = await context.Cities.FirstOrDefaultAsync(c => c.Name == "Białystok");
            if (city is not null)
            {
                user.ManagedCityId = city.Id;
                await userManager.UpdateAsync(user);
            }
        }
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (var roleName in Roles.All)
        {
            if (await roleManager.RoleExistsAsync(roleName))
                continue;

            var result = await roleManager.CreateAsync(new IdentityRole(roleName));
            if (!result.Succeeded && await roleManager.RoleExistsAsync(roleName))
                continue;
            EnsureSucceeded(result, $"Nie udało się utworzyć roli {roleName}");
        }
    }

    private static async Task SeedAdminAsync(UserManager<ApplicationUser> userManager, IConfiguration configuration,
        ILogger logger)
    {
        var email = configuration["SeedAdmin:Email"];
        var password = configuration["SeedAdmin:Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("Brak SeedAdmin:Email lub SeedAdmin:Password - pomijam tworzenie konta administratora.");
            return;
        }

        var admin = await userManager.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = "Administrator",
                LastName = "Systemu",
                DateOfBirth = new DateOnly(1990, 1, 1)
            };

            var createResult = await userManager.CreateAsync(admin, password);
            if (!createResult.Succeeded)
            {
                admin = await userManager.FindByEmailAsync(email);
                if (admin is null)
                    EnsureSucceeded(createResult, "Nie udało się utworzyć konta administratora");
            }
        }

        if (!await userManager.IsInRoleAsync(admin!, Roles.Admin))
        {
            var roleResult = await userManager.AddToRoleAsync(admin!, Roles.Admin);

            if (!roleResult.Succeeded && !await userManager.IsInRoleAsync(admin!, Roles.Admin))
                EnsureSucceeded(roleResult, "Nie udało się nadać roli Admin");
        }
    }

    private static void EnsureSucceeded(IdentityResult result, string message)
    {
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"{message}: {errors}");
        }
    }

    private static async Task SeedCitiesAsync(AppDbContext context)
    {
        if (await context.Cities.AnyAsync())
            return;

        context.Cities.AddRange(
            new City { Name = "Białystok", Region = "podlaskie" },
            new City { Name = "Gdańsk", Region = "pomorskie" },
            new City { Name = "Kraków", Region = "małopolskie" },
            new City { Name = "Warszawa", Region = "mazowieckie" },
            new City { Name = "Wrocław", Region = "dolnośląskie" });

        await context.SaveChangesAsync();
    }

    private static async Task SeedPlacesAsync(AppDbContext context, UserManager<ApplicationUser> userManager,
        IConfiguration configuration, ILogger logger)
    {
        if (await context.Places.AnyAsync())
            return;

        var adminEmail = configuration["SeedAdmin:Email"];
        var admin = string.IsNullOrWhiteSpace(adminEmail) ? null : await userManager.FindByEmailAsync(adminEmail);

        if (admin is null)
        {
            logger.LogWarning("Brak konta administratora - pomijam dodawanie przykładowych miejsc.");
            return;
        }

        var categories = (await context.Categories.ToListAsync())
            .GroupBy(c => c.Name)
            .ToDictionary(g => g.Key, g => g.First());

        var cities = (await context.Cities.ToListAsync())
            .GroupBy(c => c.Name)
            .ToDictionary(g => g.Key, g => g.First());

        foreach (var seed in PlaceSeedData.Places)
        {
            if (!categories.TryGetValue(seed.Category, out var category))
            {
                category = new Category { Name = seed.Category };
                context.Categories.Add(category);
                categories[seed.Category] = category;
            }

            if (!cities.TryGetValue(seed.City, out var city))
            {
                city = new City { Name = seed.City, Region = seed.Region };
                context.Cities.Add(city);
                cities[seed.City] = city;
            }

            context.Places.Add(new Place
            {
                Name = seed.Name,
                Description = seed.Description,
                Latitude = seed.Latitude,
                Longitude = seed.Longitude,
                Category = category,
                City = city,
                CreatedByUserId = admin.Id,
                CreatedAt = DateTime.UtcNow
            });
        }

        await context.SaveChangesAsync();
    }
}