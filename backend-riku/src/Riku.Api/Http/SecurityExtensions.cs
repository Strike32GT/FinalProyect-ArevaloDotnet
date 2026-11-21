using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Riku.Domain.Identity;
using Riku.Infrastructure.Identity;
using Riku.Infrastructure.Persistence;

namespace Riku.Api.Http;

public static class AuthorizationPolicies
{
    public const string Administrator = "Administrator";
}

public static class RateLimitPolicies
{
    public const string Authentication = "authentication";
}

public sealed class RateLimitOptions
{
    public const string SectionName = "RateLimiting";

    /// <summary>Solicitudes por minuto y por IP para toda la API.</summary>
    public int GlobalPermitPerMinute { get; set; } = 600;

    /// <summary>Intentos por minuto y por IP para registro, login y cambio de contraseña.</summary>
    public int AuthenticationPermitPerMinute { get; set; } = 10;
}

public sealed class CorsOptions
{
    public const string SectionName = "Cors";
    public const string PolicyName = "frontend";

    public string[] AllowedOrigins { get; set; } = [];
}

public static class SecurityExtensions
{
    public static IServiceCollection AddRikuSecurity(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwtOptions) =>
            {
                var jwt = jwtOptions.Value;
                bearer.MapInboundClaims = false;
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = jwt.CreateSecurityKey(),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = RikuClaimTypes.Name,
                    RoleClaimType = RikuClaimTypes.Role
                };
                bearer.Events = new JwtBearerEvents { OnTokenValidated = EnsureAccountIsCurrentAsync };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(AuthorizationPolicies.Administrator, policy => policy.RequireRole(RoleNames.Administrator));

        var limits = configuration.GetSection(RateLimitOptions.SectionName).Get<RateLimitOptions>() ?? new RateLimitOptions();
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    ClientKey(context),
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = limits.GlobalPermitPerMinute, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));

            options.AddPolicy(RateLimitPolicies.Authentication, context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    ClientKey(context),
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = limits.AuthenticationPermitPerMinute, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
        });

        var cors = configuration.GetSection(CorsOptions.SectionName).Get<CorsOptions>() ?? new CorsOptions();
        services.AddCors(options => options.AddPolicy(CorsOptions.PolicyName, policy =>
        {
            if (cors.AllowedOrigins.Length > 0)
            {
                policy.WithOrigins(cors.AllowedOrigins).AllowAnyHeader().AllowAnyMethod().WithExposedHeaders("Location");
            }
        }));

        return services;
    }

    /// <summary>
    /// Rechaza tokens de cuentas desactivadas o cuyos roles cambiaron después de emitir el token.
    /// </summary>
    private static async Task EnsureAccountIsCurrentAsync(TokenValidatedContext context)
    {
        var principal = context.Principal;
        if (!Guid.TryParse(principal?.FindFirstValue(RikuClaimTypes.Subject), out var userId))
        {
            context.Fail("El token no identifica a un usuario.");
            return;
        }

        var db = context.HttpContext.RequestServices.GetRequiredService<RikuDbContext>();
        var account = await db.Users.AsNoTracking()
            .Where(user => user.Id == userId)
            .Select(user => new { user.IsActive, Roles = user.Roles.Select(role => role.RoleId).ToList() })
            .FirstOrDefaultAsync(context.HttpContext.RequestAborted);

        if (account is null || !account.IsActive)
        {
            context.Fail("La cuenta no está activa.");
            return;
        }

        var tokenRoles = principal!.FindAll(RikuClaimTypes.Role).Select(claim => claim.Value).OrderBy(role => role);
        var currentRoles = account.Roles.Select(RoleNames.NameOf).OrderBy(role => role);
        if (!tokenRoles.SequenceEqual(currentRoles))
        {
            context.Fail("Los permisos de la cuenta cambiaron. Inicia sesión nuevamente.");
        }
    }

    private static string ClientKey(HttpContext context) =>
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
}
