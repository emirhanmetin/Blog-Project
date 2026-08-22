using Blog.Application.Abstractions.AI;
using Blog.Application.Abstractions.Identity;
using Blog.Application.Abstractions.Persistence;
using Blog.Infrastructure.AI;
using Blog.Infrastructure.Identity;
using Blog.Infrastructure.Persistence;
using Blog.Infrastructure.Persistence.Context;
using Blog.Infrastructure.Persistence.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace Blog.Infrastructure.DependencyInjection;

/// <summary>
/// Infrastructure yalnizca KENDI implementasyonlarini kaydeder.
/// Onceki surumde bu metot IPostService / ICommentService / ICategoryService
/// kayitlarini da yapiyordu; artik onlar AddApplication() icinde.
/// </summary>
public static class InfrastructureServiceRegistration
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddPersistence(configuration);
        services.AddIdentityServices(configuration);
        services.AddChatCompletion(configuration);

        return services;
    }

    /// <summary>
    /// Sohbet botunun dil modeli saglayicisi.
    /// </summary>
    /// <remarks>
    /// Saglayici "claude" komut satiri aracidir ve makinedeki Claude
    /// aboneligiyle calisir; ek fatura dogurmaz. Yapilandirmayla
    /// kapatildiginda yerini hicbir sey yapmayan istemci alir ve bot hazir
    /// sorular ile arama uzerinden calismaya devam eder. Bot once modelsiz
    /// calisir hale getirildi; boylece saglayici bir gun cevap
    /// veremediginde ortaya cikan davranis, bastan beri kullanilan
    /// davranistir.
    /// </remarks>
    private static IServiceCollection AddChatCompletion(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var section = configuration.GetSection(ClaudeCliOptions.SectionName);
        services.Configure<ClaudeCliOptions>(section);

        var options = section.Get<ClaudeCliOptions>() ?? new ClaudeCliOptions();

        if (options.Enabled)
            services.AddSingleton<IChatCompletionClient, ClaudeCliChatClient>();
        else
            services.AddSingleton<IChatCompletionClient, UnavailableChatClient>();

        return services;
    }

    private static IServiceCollection AddPersistence(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "ConnectionStrings:DefaultConnection tanimli degil. "
                + "Yerelde User Secrets, Docker'da ortam degiskeni kullanin.");

        services.AddDbContext<BlogDbContext>(options =>
            options.UseSqlServer(
                connectionString,
                sql => sql.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorNumbersToAdd: null)));

        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<IPostRepository, PostRepository>();
        services.AddScoped<ICommentRepository, CommentRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IDatabaseInitializer, DatabaseInitializer>();

        // Saglik kontrolu veritabanina bakar, dolayisiyla bir altyapi
        // ayrintisidir; sunum katmanina DbContext sizdirmamak icin burada.
        //
        // "ready" etiketi onemli: bu kontrol /health/ready altinda kosar,
        // /health/live altinda KOSMAZ. Veritabani gecici olarak erisilemez
        // oldugunda dogru tepki "trafik gonderme"dir, "sureci oldur" degil.
        services.AddHealthChecks()
            .AddDbContextCheck<BlogDbContext>("database", tags: ["ready"]);

        return services;
    }

    private static IServiceCollection AddIdentityServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddIdentity<ApplicationUser, IdentityRole>(options =>
        {
            options.Password.RequiredLength = 8;
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = true;

            options.User.RequireUniqueEmail = true;
            options.SignIn.RequireConfirmedEmail = false;

            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
        })
        .AddEntityFrameworkStores<BlogDbContext>()
        .AddDefaultTokenProviders();

        var jwtSection = configuration.GetSection(JwtSettings.SectionName);
        services.Configure<JwtSettings>(jwtSection);

        var jwtSettings = jwtSection.Get<JwtSettings>()
            ?? throw new InvalidOperationException(
                $"'{JwtSettings.SectionName}' bolumu yapilandirilmamis.");

        if (string.IsNullOrWhiteSpace(jwtSettings.SecretKey))
        {
            throw new InvalidOperationException(
                $"{JwtSettings.SectionName}:SecretKey, User Secrets veya ortam degiskeni ile tanimlanmalidir.");
        }

        if (Encoding.UTF8.GetByteCount(jwtSettings.SecretKey) < 32)
        {
            throw new InvalidOperationException(
                $"{JwtSettings.SectionName}:SecretKey en az 32 byte uzunlugunda olmalidir.");
        }

        // Kimlik dogrulama semasi da bir altyapi ayrintisidir; imzalama
        // anahtari Program.cs'e hic ugramaz.
        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),
                ValidateIssuer = true,
                ValidIssuer = jwtSettings.Issuer,
                ValidateAudience = true,
                ValidAudience = jwtSettings.Audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            };
        });

        services.AddSingleton<JwtTokenGenerator>();
        services.AddScoped<IIdentityService, IdentityService>();
        services.AddScoped<IUserLookupService, UserLookupService>();

        return services;
    }
}
