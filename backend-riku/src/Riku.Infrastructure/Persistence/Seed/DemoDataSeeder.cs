using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Riku.Application.Abstractions;
using Riku.Domain.Administration;
using Riku.Domain.Catalog;
using Riku.Domain.Scheduling;

namespace Riku.Infrastructure.Persistence.Seed;

/// <summary>
/// Datos de demostración alineados con el catálogo del frontend. Se sincronizan por nombre
/// de museo y no incluyen datos personales.
/// </summary>
internal static class DemoDataSeeder
{
    private const int SessionDays = 21;
    private static readonly string[] RetiredMuseumNames = ["Museo Central", "Museo Central - MUCEN", "Museo Amano"];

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
        new("MATE Museo Mario Testino", MuseumType.Private, "Barranco", "Av. Pedro de Osma 409", "Fotografía contemporánea y exposiciones que abren nuevas conversaciones.", "https://dynamic-media-cdn.tripadvisor.com/media/photo-o/11/87/e9/16/nueva-temporada-mate.jpg?w=900&h=500&s=1", 35m),
        new("Museo de Arte de Lima - MALI", MuseumType.Private, "Cercado de Lima", "Paseo Colón 125", "Arte peruano desde la época precolombina hasta el presente.", "https://dynamic-media-cdn.tripadvisor.com/media/photo-o/31/3a/05/85/fachada-del-museo-de.jpg?w=1200&h=-1&s=1", 30m),
        new("Museo de Arte Italiano", MuseumType.National, "Cercado de Lima", "Av. Paseo de la República 250", "Un pabellón histórico dedicado al arte italiano.", "https://museos.cultura.pe/sites/default/files/styles/cabecera_museo_full/public/museos/imagen/rnm_1862277008.JPG?itok=uPejpqQD", 0m),
        new("Museo Pachacamac", MuseumType.National, "Lurín", "Antigua Carretera Panamericana Sur km 31.5", "Un recorrido por el santuario arqueológico de Pachacamac.", "https://images.adsttc.com/media/images/56ee/2623/e58e/ce18/ce00/001b/large_jpg/_MG_0246_ALTA.jpg?1458447889", 0m),
        new("Museo Aeronáutico del Perú", MuseumType.National, "Santiago de Surco", "Av. Jorge Chávez 120", "Historia de la aviación peruana y sus protagonistas.", "https://museos.cultura.pe/sites/default/files/styles/carrusel_museo_full/public/museos/galeria/rnm_758646032.jpg?itok=jar8wwtZ", 0m),
        new("Museo Arqueológico Rafael Larco Herrera", MuseumType.Private, "Pueblo Libre", "Av. Simón Bolívar 1515", "Colecciones precolombinas, jardines y memoria del antiguo Perú.", "https://encrypted-tbn0.gstatic.com/images?q=tbn:ANd9GcTjVkMWhyw8aWthp6IgIsIVJ5_ANhdM6xBk6LA3OuxMmOoqTPnN5N7FEq0&s=10", 40m),
        new("Museo de Arte Colonial Pedro de Osma", MuseumType.Private, "Barranco", "Av. Pedro de Osma 421", "Arte virreinal y tradiciones de la época colonial peruana.", "https://encrypted-tbn0.gstatic.com/images?q=tbn:ANd9GcSxPEA4F85yK9BFseHJqlr6Onb_qoQA_CN2rCbCAXGX_Q&s=10", 25m),
        new("Museo de Arte Italiano de Lima", MuseumType.National, "Cercado de Lima", "Av. Paseo de la República 250", "Arte italiano en un edificio histórico de Lima.", "https://viajandoalima.com/wp-content/uploads/2016/03/Museo-de-arte-italiano-Lima.jpg", 0m),
        new("Museo Catedral de Lima", MuseumType.Private, "Cercado de Lima", "Plaza Mayor de Lima", "Arte sacro, historia y patrimonio de la Catedral de Lima.", "https://encrypted-tbn0.gstatic.com/images?q=tbn:ANd9GcQpBCgSroJ0lYVSelOM1afZnqVVJawg0_RbwbdKZ_J3UIcdXW5W_N1ROHo&s=10", 15m),
        new("Museo de Arte y Tradiciones Populares Instituto Riva-Agüero", MuseumType.Private, "Cercado de Lima", "Jr. Camaná 459", "Arte popular peruano, memoria y tradiciones vivas.", "https://encrypted-tbn0.gstatic.com/images?q=tbn:ANd9GcSy487iIGw_P0oHEnboPhDsc0kS_JiO3nBBpA_PHTCpMCdBMV07-1yG6bs&s=10", 12m),
        new("Museo de Arte Contemporáneo", MuseumType.Private, "Barranco", "Av. Miguel Grau 1511", "Exposiciones de arte contemporáneo peruano e internacional.", "https://encrypted-tbn0.gstatic.com/images?q=tbn:ANd9GcRomxm5RgJDFZ2NNlqCK87BqL0z7PsPxBOvpPj-6UtiASpbD_0BcwhNiOj8&s=10", 20m),
        new("Museo Naval Casa Grau", MuseumType.National, "Callao", "Jr. Medrano Silva 167", "Historia naval peruana y la memoria de Miguel Grau.", "https://consultasenlinea.mincetur.gob.pe/fichaInventario/foto.aspx?cod=555585", 0m),
        new("Museo de Arte Fernando Saldías Diaz", MuseumType.Private, "Lima", "Lima", "Espacio dedicado al arte y a la obra de Fernando Saldías Diaz.", "https://encrypted-tbn0.gstatic.com/images?q=tbn:ANd9GcQeYekKWyyyoNNxdODxD0NawAyVxIfb7HUJnZ8XXJdZrLOY8nrWTea09Vk&s=10", 15m)
    ];

    public static async Task SeedAsync(RikuDbContext db, IClock clock, ILogger logger, CancellationToken cancellationToken)
    {
        var retiredMuseums = await db.Museums
            .Where(museum => RetiredMuseumNames.Contains(museum.Name) && museum.IsActive)
            .ToListAsync(cancellationToken);

        foreach (var museum in retiredMuseums)
        {
            museum.SetActive(false);
        }

        var today = clock.LocalToday;
        var openingHours = Enum.GetValues<DayOfWeek>()
            .Select(day => day == DayOfWeek.Monday
                ? new OpeningHourDefinition(day, null, null, true)
                : new OpeningHourDefinition(day, new TimeOnly(9, 0), new TimeOnly(17, 0), false))
            .ToList();

        foreach (var demo in Museums)
        {
            var existing = await db.Museums
                .Include(museum => museum.Images)
                .FirstOrDefaultAsync(museum => museum.Name == demo.Name, cancellationToken);
            if (existing is not null)
            {
                existing.Update(new MuseumDetails(demo.Name, null, demo.Type, demo.Description, demo.Address, demo.District, "Lima", null, null));
                if (!existing.Images.Any(image => image.Url == demo.ImageUrl))
                {
                    existing.AddImage(demo.ImageUrl, demo.Name, true);
                }

                continue;
            }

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

        if (!await db.NewsArticles.AnyAsync(cancellationToken))
        {
            var publishedAt = clock.UtcNow;
            db.NewsArticles.AddRange(
                NewsArticle.Create("Noches de museo: una nueva forma de recorrer Lima", "Museos participantes extienden sus horarios para vivir el arte al caer la tarde.", "https://images.unsplash.com/photo-1564399579883-451a5d44ec08?auto=format&fit=crop&w=1400&q=85", publishedAt.AddDays(-2), true, publishedAt),
                NewsArticle.Create("Talleres familiares para mirar y crear juntos", "Actividades prácticas para que niñas, niños y adultos compartan una mañana cultural.", "https://images.unsplash.com/photo-1561214115-f2f134cc4912?auto=format&fit=crop&w=1400&q=85", publishedAt.AddDays(-4), true, publishedAt),
                NewsArticle.Create("Pachacamac abre una ruta especial de temporada", "Conoce nuevas historias de uno de los paisajes arqueológicos más importantes del país.", "https://images.unsplash.com/photo-1605651202774-7d573fd3f12d?auto=format&fit=crop&w=1400&q=85", publishedAt.AddDays(-6), true, publishedAt));
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Se sincronizaron {Count} museos de demostración con tarifas, sesiones e imágenes; se retiraron {RetiredCount} del catálogo público.", Museums.Length, retiredMuseums.Count);
    }

    private static void AddTicketType(RikuDbContext db, Guid museumId, string name, string description, short? minAge, short? maxAge, decimal amount, DateOnly validFrom)
    {
        var ticketType = TicketType.Create(museumId, name, description, minAge, maxAge).Value;
        ticketType.AddPrice(amount, TicketType.DefaultCurrency, validFrom, null);
        db.TicketTypes.Add(ticketType);
    }
}
