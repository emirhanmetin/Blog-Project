using Blog.Application.Abstractions.Services;
using Blog.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Blog.Application.DependencyInjection;

/// <summary>
/// Application katmani kendi servislerini kendisi kaydeder.
/// Onceki surumde IPostService / ICommentService / ICategoryService
/// kayitlari Infrastructure'in AddInfrastructure metodundaydi; bu, dis
/// katmanin ic katmanin bilesim ayrintilarina karar vermesi demekti ve
/// Application'i Infrastructure olmadan test etmeyi zorlastiriyordu.
/// </summary>
public static class ApplicationServiceRegistration
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IPostService, PostService>();
        services.AddScoped<ICommentService, CommentService>();
        services.AddScoped<ICategoryService, CategoryService>();

        // Yonetici paneli ozeti. Var olan servislerin hicbirine ait olmayan
        // bir gorunum oldugu icin ayri duruyor.
        services.AddScoped<IDashboardService, DashboardService>();

        // Sohbet botu. PresetAnswerService bir arayuz ardina saklanmadi:
        // ChatService ile ayni katmanda ve bagimliliklari (IPostService,
        // ICategoryService) zaten soyut oldugu icin test edilebilirligi
        // ekstra bir arayuz gerektirmiyor.
        services.AddScoped<PresetAnswerService>();
        services.AddScoped<IChatService, ChatService>();

        return services;
    }
}
