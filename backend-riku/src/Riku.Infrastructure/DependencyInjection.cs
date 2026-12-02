using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Riku.Application.Abstractions;
using Riku.Application.Common;
using Riku.Application.Identity;
using Riku.Application.Reservations;
using Riku.Infrastructure.BackgroundJobs;
using Riku.Infrastructure.Common;
using Riku.Infrastructure.Identity;
using Riku.Infrastructure.Payments;
using Riku.Infrastructure.Persistence;
using Riku.Infrastructure.Persistence.Seed;

namespace Riku.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "Riku";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<RikuOptions>().Bind(configuration.GetSection(RikuOptions.SectionName));
        services.AddOptions<DatabaseOptions>().Bind(configuration.GetSection(DatabaseOptions.SectionName));
        services.AddOptions<ReservationOptions>()
            .Bind(configuration.GetSection(ReservationOptions.SectionName))
            .Validate(options => options.PendingMinutes is > 0 and <= 120, "Reservations:PendingMinutes debe estar entre 1 y 120.")
            .ValidateOnStart();
        services.AddOptions<StripeOptions>()
            .Bind(configuration.GetSection(StripeOptions.SectionName))
            .Validate(options => !options.Enabled || (!string.IsNullOrWhiteSpace(options.SecretKey) && !string.IsNullOrWhiteSpace(options.WebhookSecret)),
                "Stripe:SecretKey y Stripe:WebhookSecret son obligatorios cuando Stripe:Enabled es true.")
            .Validate(options => Uri.TryCreate(options.FrontendBaseUrl, UriKind.Absolute, out _), "Stripe:FrontendBaseUrl debe ser una URL absoluta.")
            .ValidateOnStart();
        services.AddOptions<GoogleOptions>().Bind(configuration.GetSection(GoogleOptions.SectionName));
        services.AddOptions<TicketingOptions>().Bind(configuration.GetSection(TicketingOptions.SectionName));
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(options => System.Text.Encoding.UTF8.GetByteCount(options.SigningKey) >= JwtOptions.MinimumKeyBytes,
                $"Jwt:SigningKey debe tener al menos {JwtOptions.MinimumKeyBytes} bytes.")
            .Validate(options => options.AccessTokenMinutes is > 0 and <= 1440, "Jwt:AccessTokenMinutes debe estar entre 1 y 1440.")
            .ValidateOnStart();

        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Falta la cadena de conexión 'ConnectionStrings:{ConnectionStringName}'.");

        services.AddScoped<AuditInterceptor>();
        services.AddDbContext<RikuDbContext>((provider, options) =>
        {
            options.UseSqlServer(connectionString, sql =>
            {
                sql.MigrationsAssembly(typeof(RikuDbContext).Assembly.FullName);
                sql.EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(10), errorNumbersToAdd: null);
            });
            options.AddInterceptors(provider.GetRequiredService<AuditInterceptor>());
        });
        services.AddScoped<IRikuDbContext>(provider => provider.GetRequiredService<RikuDbContext>());

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<ICodeGenerator, CodeGenerator>();
        services.AddSingleton<Application.Identity.IPasswordHasher, PasswordHasherAdapter>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton<IGoogleIdentityValidator, GoogleIdentityValidator>();
        services.AddScoped<IPaymentStrategy, SimulatedPaymentStrategy>();
        services.AddSingleton<IStripeCheckoutGateway, StripeCheckoutGateway>();
        services.AddScoped<DatabaseInitializer>();

        services.AddHostedService<ReservationExpirationWorker>();

        return services;
    }
}
