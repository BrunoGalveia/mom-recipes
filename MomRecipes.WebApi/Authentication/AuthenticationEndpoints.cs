using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace MomRecipes.WebApi.Authentication;

internal static class AuthenticationEndpoints
{
    public static void AddRecipeAuthentication(this WebApplicationBuilder builder)
    {
        var securePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;

        builder.Services.AddSingleton<ConfiguredAccounts>();
        builder.Services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-CSRF-TOKEN";
            options.Cookie.SecurePolicy = securePolicy;
        });
        builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
        {
            options.Cookie.Name = "MomRecipes.Session";
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = securePolicy;
            options.ExpireTimeSpan = TimeSpan.FromHours(4);
            options.SlidingExpiration = false;
            options.Events.OnRedirectToLogin = context =>
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
        });
        builder.Services.AddAuthorization();
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "local",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 12, Window = TimeSpan.FromMinutes(1) }));
        });
    }

    public static void MapAuthenticationEndpoints(this WebApplication app)
    {
        var auth = app.MapGroup("/api/auth");
        auth.MapGet("/session", (HttpContext context, IAntiforgery antiforgery) => Results.Ok(new
        {
            username = context.User.Identity?.Name,
            role = context.User.FindFirstValue(ClaimTypes.Role),
            csrfToken = antiforgery.GetAndStoreTokens(context).RequestToken
        }));

        auth.MapPost("/login", async (LoginRequest request, HttpContext context,
            ConfiguredAccounts accounts, IAntiforgery antiforgery) =>
        {
            if (!await antiforgery.IsRequestValidAsync(context))
                return Results.BadRequest();

            if (request.Username is not { Length: > 0 and <= 100 } ||
                request.Password is not { Length: > 0 and <= 256 } ||
                accounts.Verify(request.Username, request.Password) is not { } account)
                return Results.Unauthorized();

            var identity = new ClaimsIdentity(
                [new Claim(ClaimTypes.Name, account.Username), new Claim(ClaimTypes.Role, account.Role)],
                CookieAuthenticationDefaults.AuthenticationScheme);
            await context.SignInAsync(new ClaimsPrincipal(identity));
            return Results.NoContent();
        }).RequireRateLimiting("login");

        auth.MapPost("/logout", async (HttpContext context, IAntiforgery antiforgery) =>
        {
            if (!await antiforgery.IsRequestValidAsync(context))
                return Results.BadRequest();

            await context.SignOutAsync();
            return Results.NoContent();
        }).RequireAuthorization();
    }

    private sealed record LoginRequest(string Username, string Password);
}
