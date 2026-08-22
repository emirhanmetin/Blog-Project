using Blog.Application.Abstractions.Persistence;
using Blog.Application.Common.Identity;
using Blog.Infrastructure.Identity;
using Blog.Infrastructure.Persistence.Context;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Blog.Infrastructure.Persistence;

/// <summary>
/// Migration uygulama ve baslangic verisi ekleme. Onceki surumde bu kod
/// Program.cs icinde bir using-scope blogundaydi ve sunum katmanini
/// BlogDbContext, RoleManager, UserManager tiplerine bagliyordu.
/// </summary>
internal sealed class DatabaseInitializer : IDatabaseInitializer
{
    private readonly BlogDbContext _context;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IConfiguration _configuration;
    private readonly ILogger<DatabaseInitializer> _logger;

    public DatabaseInitializer(
        BlogDbContext context,
        RoleManager<IdentityRole> roleManager,
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration,
        ILogger<DatabaseInitializer> logger)
    {
        _context = context;
        _roleManager = roleManager;
        _userManager = userManager;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        // Migration'lar seed'den ONCE uygulanir: bos bir veritabaniyla acilan
        // container'da tablolar aksi halde hic olusmaz ve seeder
        // "Invalid object name 'AspNetRoles'" ile patlar.
        _logger.LogInformation("Applying database migrations...");
        await _context.Database.MigrateAsync(cancellationToken);

        await SeedRolesAsync();
        await SeedAdminUserAsync();

        await new DemoDataSeeder(_context, _userManager, _logger).SeedAsync(cancellationToken);

        _logger.LogInformation("Database migration and seeding completed.");
    }

    private async Task SeedRolesAsync()
    {
        foreach (var roleName in Roles.All)
        {
            if (!await _roleManager.RoleExistsAsync(roleName))
                await _roleManager.CreateAsync(new IdentityRole(roleName));
        }
    }

    /// <summary>
    /// Yonetici hesabi yapilandirmadan okunur. Sabit bir parolayi kaynak
    /// koda gommek, urunun her kurulumunun bilinen bir hesapla acilmasi
    /// demektir; degerler .env / ortam degiskeni ile verilir.
    /// </summary>
    private async Task SeedAdminUserAsync()
    {
        var email = _configuration["SeedAdmin:Email"];
        var password = _configuration["SeedAdmin:Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            _logger.LogWarning(
                "SeedAdmin:Email / SeedAdmin:Password tanimli degil; yonetici hesabi olusturulmadi.");
            return;
        }

        if (await _userManager.FindByEmailAsync(email) is not null)
            return;

        var adminUser = new ApplicationUser("Sistem", "Yöneticisi", email);
        var result = await _userManager.CreateAsync(adminUser, password);

        if (result.Succeeded)
        {
            await _userManager.AddToRoleAsync(adminUser, Roles.Admin);
            _logger.LogInformation("Administrator account {Email} created.", email);
            return;
        }

        _logger.LogError(
            "Failed to seed the administrator account: {Errors}",
            string.Join(", ", result.Errors.Select(error => error.Description)));
    }
}
