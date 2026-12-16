using ANQS.COMP019.Web.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ANQS.COMP019.Web.Data
{
    public static class IdentitySeeder
    {
        private static readonly (string Code, string Title)[] DefaultSubjects =
        [
            ("COMP 005", "Computer Programming 2"),
            ("COMP 006", "Data Structures and Algorithms"),
            ("COMP 009", "Object-Oriented Programming"),
            ("COMP 019", "Applications Development and Emerging Technologies"),
            ("COSC 201", "Discrete Structures 2"),
            ("MATH 018", "Calculus I"),
            ("GEED 008", "Ethics"),
            ("PATHFIT 003", "Physical Activity Towards Health and Fitness 3")
        ];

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
                    logger.LogWarning(
                        "Database is not reachable yet; skipping Identity seeding.");
                    return;
                }

                await SeedSubjectsAsync(db);

                var roleManager =
                    services.GetRequiredService<RoleManager<IdentityRole>>();

                var userManager =
                    services.GetRequiredService<UserManager<ApplicationUser>>();

                // Seed application roles.
                foreach (var roleName in Roles.All)
                {
                    if (!await roleManager.RoleExistsAsync(roleName))
                    {
                        var roleResult = await roleManager.CreateAsync(
                            new IdentityRole(roleName));

                        if (!roleResult.Succeeded)
                        {
                            logger.LogWarning(
                                "Failed to create role {Role}: {Errors}",
                                roleName,
                                string.Join("; ",
                                    roleResult.Errors.Select(e => e.Description)));

                            return;
                        }
                    }
                }

                // Skip administrator creation if one already exists.
                var existingAdmins =
                    await userManager.GetUsersInRoleAsync(Roles.Admin);

                if (existingAdmins.Count > 0)
                {
                    return;
                }

                // Read administrator credentials from configuration.
                var studentId = configuration["SeedAdmin:StudentID"];
                var firstName = configuration["SeedAdmin:FirstName"];
                var lastName = configuration["SeedAdmin:LastName"];
                var password = configuration["SeedAdmin:Password"];

                if (string.IsNullOrWhiteSpace(studentId)
                    || string.IsNullOrWhiteSpace(firstName)
                    || string.IsNullOrWhiteSpace(lastName)
                    || string.IsNullOrWhiteSpace(password))
                {
                    logger.LogWarning(
                        "SeedAdmin configuration is missing. " +
                        "Skipping initial administrator seeding.");

                    return;
                }

                var normalizedStudentId =
                    studentId.Trim().ToUpperInvariant();

                var adminUser =
                    await userManager.FindByNameAsync(normalizedStudentId);

                // Prevent automatic promotion of an existing account.
                if (adminUser is not null)
                {
                    logger.LogWarning(
                        "The initial administrator username already exists. " +
                        "Skipping automatic Admin assignment.");

                    return;
                }

                // Create the initial approved administrator.
                adminUser = new ApplicationUser
                {
                    UserName = normalizedStudentId,
                    StudentID = normalizedStudentId,
                    FirstName = firstName.Trim(),
                    LastName = lastName.Trim(),
                    IsApproved = true,
                    AccountStatus = "ACTIVE"
                };

                var createResult =
                    await userManager.CreateAsync(adminUser, password);

                if (!createResult.Succeeded)
                {
                    logger.LogWarning(
                        "Failed to create seeded Admin user: {Errors}",
                        string.Join("; ",
                            createResult.Errors.Select(e => e.Description)));

                    return;
                }

                // Assign the administrator role.
                var addRoleResult =
                    await userManager.AddToRoleAsync(adminUser, Roles.Admin);

                if (!addRoleResult.Succeeded)
                {
                    logger.LogWarning(
                        "Failed to assign Admin role to seeded user: {Errors}",
                        string.Join("; ",
                            addRoleResult.Errors.Select(e => e.Description)));

                    return;
                }

                logger.LogInformation(
                    "Initial administrator seeded successfully.");
            }
            catch (Exception ex)
            {
                logger.LogWarning(
                    ex,
                    "Identity seeding could not be completed.");
            }
        }

        private static async Task SeedSubjectsAsync(ApplicationDbContext db)
        {
            var existingCodes = await db.Subjects
                .Select(s => s.CourseCode)
                .ToListAsync();

            var existingSet = new HashSet<string>(
                existingCodes,
                StringComparer.OrdinalIgnoreCase);

            var missingSubjects = DefaultSubjects
                .Where(s => !existingSet.Contains(s.Code))
                .Select(s => new Subject
                {
                    CourseCode = s.Code,
                    CourseTitle = s.Title
                })
                .ToList();

            if (missingSubjects.Count > 0)
            {
                db.Subjects.AddRange(missingSubjects);
                await db.SaveChangesAsync();
            }
        }
    }
}