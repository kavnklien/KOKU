using ANQS.COMP019.Web.Models.Entities;
using Microsoft.AspNetCore.Identity;

namespace ANQS.COMP019.Web.Data
{
    public static class IdentitySeeder
    {
        public static async Task SeedAsync(
            IServiceProvider services,
            IConfiguration configuration,
            IHostEnvironment env,
            ILogger logger)
        {
            try
            {
                var db = services.GetRequiredService<ApplicationDbContext>();
                if (!await db.Database.CanConnectAsync())
                {
                    logger.LogWarning("Database is not reachable yet; skipping Identity role/admin seeding.");
                    return;
                }

                var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
                var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

                foreach (var roleName in Roles.All)
                {
                    if (!await roleManager.RoleExistsAsync(roleName))
                    {
                        var roleResult = await roleManager.CreateAsync(new IdentityRole(roleName));
                        if (!roleResult.Succeeded)
                        {
                            logger.LogWarning("Failed to create role {Role}: {Errors}",
                                roleName,
                                string.Join("; ", roleResult.Errors.Select(e => e.Description)));
                        }
                    }
                }

                var existingAdmins = await userManager.GetUsersInRoleAsync(Roles.Admin);
                if (existingAdmins.Count > 0)
                {
                    return;
                }

                var studentId = configuration["SeedAdmin:StudentID"];
                var firstName = configuration["SeedAdmin:FirstName"];
                var lastName = configuration["SeedAdmin:LastName"];
                var password = configuration["SeedAdmin:Password"];

                if (string.IsNullOrWhiteSpace(studentId)
                    || string.IsNullOrWhiteSpace(firstName)
                    || string.IsNullOrWhiteSpace(lastName)
                    || string.IsNullOrWhiteSpace(password))
                {
                    if (!env.IsDevelopment())
                    {
                        logger.LogWarning("SeedAdmin configuration is missing in non-Development environment; skipping initial Admin seeding.");
                        return;
                    }

                    studentId = "0000-00000-MN-0";
                    firstName = "Class";
                    lastName = "President";
                    password = "KokuAdmin1!";
                }

                var normalizedStudentId = studentId.Trim().ToUpperInvariant();
                var adminUser = await userManager.FindByNameAsync(normalizedStudentId);
                if (adminUser is null)
                {
                    adminUser = new ApplicationUser
                    {
                        UserName = normalizedStudentId,
                        StudentID = normalizedStudentId,
                        FirstName = firstName.Trim(),
                        LastName = lastName.Trim(),
                        AccountStatus = "ACTIVE"
                    };

                    var createResult = await userManager.CreateAsync(adminUser, password);
                    if (!createResult.Succeeded)
                    {
                        logger.LogWarning("Failed to create seeded Admin user: {Errors}",
                            string.Join("; ", createResult.Errors.Select(e => e.Description)));
                        return;
                    }
                }

                if (!await userManager.IsInRoleAsync(adminUser, Roles.Admin))
                {
                    var addRoleResult = await userManager.AddToRoleAsync(adminUser, Roles.Admin);
                    if (!addRoleResult.Succeeded)
                    {
                        logger.LogWarning("Failed to assign Admin role to seeded user: {Errors}",
                            string.Join("; ", addRoleResult.Errors.Select(e => e.Description)));
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Skipping Identity seeding because the database schema is not ready yet.");
            }
        }
    }
}
