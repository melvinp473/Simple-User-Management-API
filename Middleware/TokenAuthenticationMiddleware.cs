namespace UserManagementAPI.Middleware;

public class TokenAuthenticationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IConfiguration _configuration;
    private readonly ILogger<TokenAuthenticationMiddleware> _logger;

    public TokenAuthenticationMiddleware(
        RequestDelegate next,
        IConfiguration configuration,
        ILogger<TokenAuthenticationMiddleware> logger)
    {
        _next = next;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (ShouldSkipAuthentication(context))
        {
            await _next(context);
            return;
        }

        var expectedToken = _configuration["Authentication:ApiToken"];

        if (string.IsNullOrWhiteSpace(expectedToken))
        {
            _logger.LogWarning("API token is not configured.");
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/json";

            await context.Response.WriteAsJsonAsync(new
            {
                error = "Authentication is not configured."
            });

            return;
        }

        var providedToken = GetTokenFromRequest(context);

        if (string.IsNullOrWhiteSpace(providedToken) || providedToken != expectedToken)
        {
            _logger.LogWarning(
                "Unauthorized request to {Path}.",
                context.Request.Path
            );

            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "application/json";

            await context.Response.WriteAsJsonAsync(new
            {
                error = "Unauthorized."
            });

            return;
        }

        await _next(context);
    }

    private static string? GetTokenFromRequest(HttpContext context)
    {
        var authorizationHeader = context.Request.Headers.Authorization.FirstOrDefault();

        if (!string.IsNullOrWhiteSpace(authorizationHeader) &&
            authorizationHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return authorizationHeader["Bearer ".Length..].Trim();
        }

        if (context.Request.Headers.TryGetValue("X-API-Token", out var apiToken))
        {
            return apiToken.FirstOrDefault();
        }

        return null;
    }

    private static bool ShouldSkipAuthentication(HttpContext context)
    {
        var path = context.Request.Path;

        return path.StartsWithSegments("/")
            && path == "/"
            || path.StartsWithSegments("/swagger");
    }
}
