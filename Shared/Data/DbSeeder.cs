using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Pulse.Modules.Identity.Domain;
using Pulse.Modules.QueueManagement.Domain;

namespace Pulse.Shared.Data;

/// <summary>
/// Seeds the roles, a default administrator account, and the starter
/// queues so a freshly-cloned repository is immediately demonstrable
/// after `docker compose up` without any manual setup steps.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<PulseRole>>();
        var userManager = services.GetRequiredService<UserManager<PulseUser>>();
        var db = services.GetRequiredService<PulseDbContext>();

        foreach (var roleName in PulseRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
                await roleManager.CreateAsync(new PulseRole { Name = roleName });
        }

        const string adminEmail = "admin@pulse.local";
        var admin = await userManager.FindByEmailAsync(adminEmail);
        if (admin is null)
        {
            admin = new PulseUser { UserName = adminEmail, Email = adminEmail, DisplayName = "System Administrator", EmailConfirmed = true };
            var result = await userManager.CreateAsync(admin, "ChangeMe123!");
            if (result.Succeeded)
                await userManager.AddToRoleAsync(admin, PulseRoles.Administrator);
        }

        if (!await db.Queues.AnyAsync())
        {
            db.Queues.AddRange(
                new Queue { Name = "HIGH_PRIORITY", Priority = 3, Status = QueueStatus.Active, Description = "Time-critical jobs" },
                new Queue { Name = "DEFAULT", Priority = 1, Status = QueueStatus.Active, Description = "Standard background work" },
                new Queue { Name = "LOW_PRIORITY", Priority = 0, Status = QueueStatus.Active, Description = "Best-effort background work" },
                new Queue { Name = "REPORTS", Priority = 1, Status = QueueStatus.Active, Description = "Scheduled report generation" }
            );
            await db.SaveChangesAsync();
        }
    }
}
