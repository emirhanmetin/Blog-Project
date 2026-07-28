using Blog.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace Blog.Infrastructure.Identity;

public static class IdentitySeeder
{
    public static async Task SeedAsync(
        RoleManager<IdentityRole> roleManager,
        UserManager<ApplicationUser> userManager)
    {
        await SeedRolesAsync(roleManager);
        await SeedAdminUserAsync(userManager);
    }

    private static async Task SeedRolesAsync(
        RoleManager<IdentityRole> roleManager)
    {
        string[] roles = [Roles.Admin, Roles.Author, Roles.Member];

        foreach (var roleName in roles)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(
                    new IdentityRole(roleName));
            }
        }
    }

    private static async Task SeedAdminUserAsync(
        UserManager<ApplicationUser> userManager)
    {
        const string adminEmail = "admin@blog.com";
        const string adminPassword = "Admin123*";

        var adminUser =
            await userManager.FindByEmailAsync(adminEmail);

        if (adminUser is null)
        {
            adminUser = new ApplicationUser(
                firstName: "System",
                lastName: "Administrator",
                email: adminEmail);
            var createResult =
                await userManager.CreateAsync(
                    adminUser,
                    adminPassword);
            if (createResult.Succeeded)
            {
                await userManager.AddToRoleAsync(
                    adminUser,
                    Roles.Admin);
            }
        }
    }
}