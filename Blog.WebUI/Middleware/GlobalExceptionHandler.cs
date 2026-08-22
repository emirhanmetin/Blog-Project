using Blog.Application.Common.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Blog.WebUI.Middleware;

/// <summary>
/// Application katmaninin istisnalarini HTTP durum kodlarina cevirir.
/// Bu esleme tek bir yerde durur; onceki surumde her controller action'i
/// kendi try/catch blogunda ayni donusumu tekrar ediyordu.
/// </summary>
internal sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetailsService;
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(
        IProblemDetailsService problemDetailsService,
        ILogger<GlobalExceptionHandler> logger)
    {
        _problemDetailsService = problemDetailsService;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = Translate(exception);

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            // Beklenmeyen hata: tam istisna loglanir, istemciye sizdirilmaz.
            _logger.LogError(
                exception,
                "Unhandled exception for {Method} {Path}",
                httpContext.Request.Method,
                httpContext.Request.Path);
        }
        else
        {
            _logger.LogInformation(
                "Request failed with {StatusCode} for {Method} {Path}: {Detail}",
                statusCode,
                httpContext.Request.Method,
                httpContext.Request.Path,
                detail);
        }

        httpContext.Response.StatusCode = statusCode;

        return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = detail,
                // Korelasyon kimligi burada EKLENMIYOR: onu her hata govdesi
                // icin tek noktadan ekleyen CustomizeProblemDetails var
                // (Program.cs). Burada da eklemek, ayni bilginin iki yerden
                // yonetilmesi demek olurdu.
                Instance = $"{httpContext.Request.Method} {httpContext.Request.Path}"
            }
        });
    }

    private static (int StatusCode, string Title, string Detail) Translate(Exception exception) => exception switch
    {
        NotFoundException ex =>
            (StatusCodes.Status404NotFound, "Resource not found", ex.Message),

        ForbiddenAccessException ex =>
            (StatusCodes.Status403Forbidden, "Forbidden", ex.Message),

        ConflictException ex =>
            (StatusCodes.Status409Conflict, "Conflict", ex.Message),

        // Domain invariant ihlalleri (Post.SetTitle, Category.SetName ...)
        // ve servis girdisi dogrulamalari.
        ArgumentException ex =>
            (StatusCodes.Status400BadRequest, "Invalid request", ex.Message),

        // 499: istemci baglantiyi kesti. StatusCodes sabitlerinde yok
        // (resmi bir HTTP kodu degil, Nginx kaynakli yaygin bir kullanim).
        OperationCanceledException =>
            (499, "Request cancelled", "The request was cancelled by the client."),

        _ => (StatusCodes.Status500InternalServerError,
              "An unexpected error occurred",
              "The request could not be completed. See server logs for details.")
    };
}
