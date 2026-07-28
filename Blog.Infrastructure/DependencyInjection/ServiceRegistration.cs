using Blog.Application.Abstractions.Persistence;
using Blog.Application.Services;
using Blog.Infrastructure.Identity;
using Blog.Infrastructure.Persistence.Context;
using Blog.Infrastructure.Persistence.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Blog.Infrastructure.DependencyInjection
{
    public static class ServiceRegistration
    {
        public static IServiceCollection AddInfrastructure(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            // ============ DATABASE YAPILANDIRMASI ============
            // IConfiguration, yakalanan parametre yerine service provider'dan aliniyor.
            // Bu, ASP.NET Core'un onerdigi desendir: DbContextOptions scope basina
            // uretildigi icin yapilandirma her seferinde canli container'dan okunur.
            services.AddDbContext<BlogDbContext>((serviceProvider, options) =>
            {
                var config = serviceProvider.GetRequiredService<IConfiguration>();

                options.UseSqlServer(
                    config.GetConnectionString("DefaultConnection")
                        ?? throw new InvalidOperationException(
                            "ConnectionStrings:DefaultConnection tanimli degil. "
                            + "Yerelde User Secrets, Docker'da ortam degiskeni kullanin."),
                    sql => sql.EnableRetryOnFailure(
                        // Container ortaminda SQL Server healthcheck'i gecse bile ilk
                        // baglanti gecici hata verebilir; retry bunu emer.
                        maxRetryCount: 3,
                        maxRetryDelay: TimeSpan.FromSeconds(5),
                        errorNumbersToAdd: null));
            });

            // ============ REPOSITORY KAYDEDILMESI ============
            services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
            services.AddScoped<IPostRepository, PostRepository>();
            services.AddScoped<ICommentRepository, CommentRepository>();
            services.AddScoped<ICategoryRepository, CategoryRepository>();

            // ============ UNIT OF WORK KAYDEDILMESI ============
            services.AddScoped<IUnitOfWork, UnitOfWork>();

            // ============ SERVICE KATMANI KAYDEDILMESI ============
            services.AddScoped<IPostService, PostService>();
            services.AddScoped<ICommentService, CommentService>();
            services.AddScoped<ICategoryService, CategoryService>();

            // ============ IDENTITY YAPILANDIRMASI ============
            services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                // Şifre kuralları
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;

                // Email onayı
                options.SignIn.RequireConfirmedEmail = false;

                // Hesap kilitleme
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddEntityFrameworkStores<BlogDbContext>()
            .AddDefaultTokenProviders();

            return services;
        }
    }
}
