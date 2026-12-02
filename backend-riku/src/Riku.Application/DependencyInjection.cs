using Microsoft.Extensions.DependencyInjection;
using Riku.Application.Administration;
using Riku.Application.Catalog;
using Riku.Application.Identity;
using Riku.Application.Reservations;
using Riku.Application.Scheduling;
using Riku.Application.Ticketing;

namespace Riku.Application;

public static class DependencyInjection
{
    /// <summary>Registra los casos de uso de cada módulo con ciclo de vida por solicitud.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Identity
        services.AddScoped<AuthService>();
        services.AddScoped<ProfileService>();
        services.AddScoped<UserAdminService>();

        // Catalog
        services.AddScoped<MuseumService>();

        // Scheduling
        services.AddScoped<SessionService>();
        services.AddScoped<TicketTypeService>();
        services.AddScoped<ISessionBookingService, SessionBookingService>();

        // Reservations
        services.AddScoped<ReservationReader>();
        services.AddScoped<ReservationService>();

        // Ticketing
        services.AddScoped<TicketService>();
        services.AddScoped<IReservationEventHandler, TicketIssuer>();

        // Administration
        services.AddScoped<AdministrationService>();
        services.AddScoped<AnalyticsService>();
        services.AddScoped<NewsService>();

        return services;
    }
}
