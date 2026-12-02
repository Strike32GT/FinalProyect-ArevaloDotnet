using System.Net.Http.Json;
using Riku.Application.Catalog;
using Riku.Application.Scheduling;
using Riku.Domain.Catalog;

namespace Riku.IntegrationTests.Infrastructure;

public sealed record TestMuseum(Guid MuseumId, Guid SessionId, Guid AdultTypeId, Guid ChildTypeId);

/// <summary>Crea museos, tarifas y sesiones mediante la API administrativa.</summary>
public static class TestCatalog
{
    public static async Task<TestMuseum> CreateAsync(HttpClient admin, decimal adultPrice = 30m, decimal childPrice = 15m, int capacity = 10, int daysAhead = 3, MuseumType museumType = MuseumType.Private)
    {
        var name = $"Museo de prueba {Guid.NewGuid():N}";
        var museumResponse = await admin.PostAsJsonAsync("/api/admin/museums", new MuseumUpsertRequest(
            name, null, museumType, "Museo creado por pruebas de integración.", "Av. Prueba 123", "Miraflores", "Lima", -12.12m, -77.03m), RikuApiFactory.Json);
        museumResponse.EnsureSuccessStatusCode();
        var museum = (await museumResponse.Content.ReadFromJsonAsync<MuseumDetailDto>(RikuApiFactory.Json))!;

        var today = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1);
        var adult = await CreateTicketTypeAsync(admin, museum.Id, "Adulto", adultPrice, today);
        var child = await CreateTicketTypeAsync(admin, museum.Id, "Niño", childPrice, today);

        var sessionResponse = await admin.PostAsJsonAsync("/api/admin/sessions", new CreateSessionRequest(
            museum.Id, DateOnly.FromDateTime(DateTime.UtcNow).AddDays(daysAhead), new TimeOnly(10, 0), new TimeOnly(12, 0), capacity), RikuApiFactory.Json);
        sessionResponse.EnsureSuccessStatusCode();
        var session = (await sessionResponse.Content.ReadFromJsonAsync<SessionDto>(RikuApiFactory.Json))!;

        return new TestMuseum(museum.Id, session.Id, adult, child);
    }

    private static async Task<Guid> CreateTicketTypeAsync(HttpClient admin, Guid museumId, string name, decimal price, DateOnly validFrom)
    {
        var response = await admin.PostAsJsonAsync($"/api/admin/museums/{museumId}/ticket-types",
            new CreateTicketTypeRequest(name, $"Entrada {name}", null, null, price, "PEN", validFrom), RikuApiFactory.Json);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TicketTypeDto>(RikuApiFactory.Json))!.Id;
    }
}
