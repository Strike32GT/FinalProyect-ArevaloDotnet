using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Riku.Application.Abstractions;
using Riku.Domain.Catalog;
using Riku.Domain.Scheduling;

namespace Riku.Infrastructure.Persistence.Seed;

/// <summary>
/// Datos de demostración alineados con el catálogo del frontend. Solo se cargan si la base
/// no contiene museos. No incluye datos personales.
/// </summary>
internal static class DemoDataSeeder
{
    private const int SessionDays = 21;

    private sealed record DemoMuseum(
        string Name,
        MuseumType Type,
        string District,
        string Address,
        string Description,
        string ImageUrl,
        decimal AdultPrice);

    private static readonly DemoMuseum[] Museums =
    [
        new("Museo de Arte de Lima", MuseumType.National, "Cercado de Lima", "Paseo Colón 125", "Una mirada amplia al arte peruano desde la época precolombina hasta hoy.", "https://images.unsplash.com/photo-1564399579883-451a5d44ec08?auto=format&fit=crop&w=1200&q=85", 30m),
        new("Museo Larco", MuseumType.Private, "Pueblo Libre", "Av. Simón Bolívar 1515", "Arte precolombino, jardines y una colección que dialoga con el presente.", "https://images.unsplash.com/photo-1554907984-15263bfd63bd?auto=format&fit=crop&w=1200&q=85", 40m),
        new("Museo de Sitio Pachacamac", MuseumType.National, "Lurín", "Antigua Carretera Panamericana Sur km 31.5", "Recorre un paisaje arqueológico fundamental de la costa peruana.", "https://images.unsplash.com/photo-1561214115-f2f134cc4912?auto=format&fit=crop&w=1200&q=85", 15m),
        new("Museo Nacional de la Cultura Peruana", MuseumType.National, "Cercado de Lima", "Av. Alfonso Ugarte 650", "Conoce las expresiones populares que forman parte de nuestra identidad.", "https://images.unsplash.com/photo-1577083552431-6e5fd01aa342?auto=format&fit=crop&w=1200&q=85", 0m),
        new("Museo de Arte Italiano", MuseumType.National, "Cercado de Lima", "Paseo de la República 250", "Un pabellón histórico dedicado al arte italiano y a los encuentros culturales.", "https://images.unsplash.com/photo-1549490349-8643362247b5?auto=format&fit=crop&w=1200&q=85", 10m),
        new("Museo Central", MuseumType.Private, "Cercado de Lima", "Jr. Lampa 274", "Arte, memoria y arquitectura en el centro histórico de la ciudad.", "https://images.unsplash.com/photo-1561214115-f2f134cc4912?auto=format&fit=crop&w=1200&q=85", 20m),
        new("MATE Museo Mario Testino", MuseumType.Private, "Barranco", "Av. Pedro de Osma 409", "Fotografía contemporánea y exposiciones que abren nuevas conversaciones.", "https://images.unsplash.com/photo-1531058020387-3be344556be6?auto=format&fit=crop&w=1200&q=85", 35m),
        new("Museo Amano", MuseumType.Private, "Miraflores", "Calle Retiro 160", "Textiles ancestrales y la memoria de las sociedades prehispánicas.", "https://images.unsplash.com/photo-1577083288073-40892c0860a4?auto=format&fit=crop&w=1200&q=85", 30m)
    ];

    public static async Task SeedAsync(RikuDbContext db, IClock clock, ILogger logger, CancellationToken cancellationToken)
    {
        if (await db.Museums.AnyAsync(cancellationToken))
        {
            return;
        }

        var today = clock.LocalToday;
        var openingHours = Enum.GetValues<DayOfWeek>()
            .Select(day => day == DayOfWeek.Monday
                ? new OpeningHourDefinition(day, null, null, true)
                : new OpeningHourDefinition(day, new TimeOnly(9, 0), new TimeOnly(17, 0), false))
            .ToList();

        foreach (var demo in Museums)
        {
            var museum = Museum.Create(
                new MuseumDetails(demo.Name, null, demo.Type, demo.Description, demo.Address, demo.District, "Lima", null, null),
                clock.UtcNow);
            museum.AddImage(demo.ImageUrl, demo.Name, true);
            museum.ReplaceOpeningHours(openingHours);
            db.Museums.Add(museum);

            AddTicketType(db, museum.Id, "Adulto", "Visitantes de 18 a 64 años.", 18, 64, demo.AdultPrice, today);
            AddTicketType(db, museum.Id, "Niño", "Visitantes de 3 a 17 años.", 3, 17, Math.Round(demo.AdultPrice / 2, 2), today);
            AddTicketType(db, museum.Id, "Adulto mayor", "Visitantes de 65 años a más.", 65, null, Math.Round(demo.AdultPrice / 2, 2), today);

            for (var offset = 1; offset <= SessionDays; offset++)
            {
                var date = today.AddDays(offset);
                if (date.DayOfWeek == DayOfWeek.Monday)
                {
                    continue;
                }

                db.VisitSessions.Add(VisitSession.Create(museum.Id, date, new TimeOnly(10, 0), new TimeOnly(12, 0), 60).Value);
                db.VisitSessions.Add(VisitSession.Create(museum.Id, date, new TimeOnly(15, 0), new TimeOnly(17, 0), 60).Value);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Se cargaron {Count} museos de demostración con tarifas y sesiones.", Museums.Length);
    }

    private static void AddTicketType(RikuDbContext db, Guid museumId, string name, string description, short? minAge, short? maxAge, decimal amount, DateOnly validFrom)
    {
        var ticketType = TicketType.Create(museumId, name, description, minAge, maxAge).Value;
        ticketType.AddPrice(amount, TicketType.DefaultCurrency, validFrom, null);
        db.TicketTypes.Add(ticketType);
    }
}
