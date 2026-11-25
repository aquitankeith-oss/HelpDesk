using HelpDesk.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Data;

/// <summary>
/// Creates demo users for DEVELOPMENT only. Passwords must go through Identity's
/// UserManager so they are properly hashed, which is why this is not in the migration.
/// </summary>
public static class DbSeeder
{
    private const string DemoPassword = "Demo@12345";

    // Department IDs match the seeded Departments: 1 IT Support, 2 HR, 3 Finance, 4 Sales
    private static readonly (string Email, string FullName, int DepartmentId, string Role)[] DemoUsers =
    {
        ("admin@helpdesk.local", "Maria Santos",   1, RoleNames.Administrator),
        ("tech1@helpdesk.local", "Juan dela Cruz", 1, RoleNames.Technician),
        ("emp1@helpdesk.local",  "Liza Ramos",     3, RoleNames.Employee),
        ("emp2@helpdesk.local",  "Carlo Mendoza",  2, RoleNames.Employee)
    };

    public static async Task SeedDemoUsersAsync(IServiceProvider services)
    {
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

        try
        {
            var db = services.GetRequiredService<ApplicationDbContext>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

            // Skip quietly if the database has not been migrated yet.
            var applied = await db.Database.GetAppliedMigrationsAsync();
            var pending = await db.Database.GetPendingMigrationsAsync();
            if (!applied.Any() || pending.Any())
            {
                logger.LogWarning("Database is not fully migrated. Run Update-Database, then restart. Demo users were not seeded.");
                return;
            }

            foreach (var (email, fullName, departmentId, role) in DemoUsers)
            {
                var user = await userManager.FindByEmailAsync(email);
                if (user is not null)
                {
                    var userChanged = false;
                    if (!user.IsActive)
                    {
                        user.IsActive = true;
                        userChanged = true;
                    }

                    if (!user.EmailConfirmed)
                    {
                        user.EmailConfirmed = true;
                        userChanged = true;
                    }

                    if (!await userManager.CheckPasswordAsync(user, DemoPassword))
                    {
                        var resetToken = await userManager.GeneratePasswordResetTokenAsync(user);
                        var resetResult = await userManager.ResetPasswordAsync(user, resetToken, DemoPassword);
                        if (!resetResult.Succeeded)
                        {
                            logger.LogWarning("Could not reset demo user password for {Email}: {Errors}",
                                email, string.Join("; ", resetResult.Errors.Select(e => e.Description)));
                            continue;
                        }
                    }

                    if (user.AccessFailedCount != 0)
                    {
                        await userManager.ResetAccessFailedCountAsync(user);
                    }

                    if (user.LockoutEnd is not null)
                    {
                        await userManager.SetLockoutEndDateAsync(user, null);
                    }

                    if (userChanged)
                    {
                        await userManager.UpdateAsync(user);
                    }

                    if (!await userManager.IsInRoleAsync(user, role))
                    {
                        await userManager.AddToRoleAsync(user, role);
                    }

                    continue;
                }

                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FullName = fullName,
                    DepartmentId = departmentId,
                    EmailConfirmed = true,
                    IsActive = true
                };

                var result = await userManager.CreateAsync(user, DemoPassword);
                if (!result.Succeeded)
                {
                    logger.LogWarning("Could not create demo user {Email}: {Errors}",
                        email, string.Join("; ", result.Errors.Select(e => e.Description)));
                    continue;
                }

                await userManager.AddToRoleAsync(user, role);

                // Technicians are identified by a TechnicianProfile row (design rule).
                if (role == RoleNames.Technician)
                {
                    db.TechnicianProfiles.Add(new TechnicianProfile
                    {
                        UserId = user.Id,
                        Specialization = "Email and desktop support"
                    });
                    await db.SaveChangesAsync();
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Demo user seeding was skipped.");
        }
    }
}