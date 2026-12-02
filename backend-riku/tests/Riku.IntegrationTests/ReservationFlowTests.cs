using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Riku.Application.Common;
using Riku.Application.Reservations;
using Riku.Application.Scheduling;
using Riku.Application.Ticketing;
using Riku.Domain.Catalog;
using Riku.Domain.Reservations;
using Riku.Domain.Ticketing;
using Riku.Infrastructure.Persistence;
using Riku.IntegrationTests.Infrastructure;

namespace Riku.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class ReservationFlowTests(RikuApiFactory factory)
{
    private static readonly System.Text.Json.JsonSerializerOptions Json = RikuApiFactory.Json;

    [Fact]
    public async Task Visitor_reserves_pays_receives_tickets_and_admin_validates_them()
    {
        var admin = await factory.CreateAdminClientAsync();
        var museum = await TestCatalog.CreateAsync(admin, adultPrice: 30m, childPrice: 15m, capacity: 5);
        var (visitor, _) = await factory.CreateVisitorAsync();

        // Disponibilidad pública con precios resueltos por el backend.
        var anonymous = factory.CreateClient();
        var sessions = await anonymous.GetFromJsonAsync<PagedResult<SessionDto>>($"/api/museums/{museum.MuseumId}/sessions", Json);
        var session = Assert.Single(sessions!.Items);
        Assert.True(session.IsBookable);
        Assert.Contains(session.Prices, price => price.TicketTypeName == "Adulto" && price.Amount == 30m);

        // Crear reserva: queda pendiente y descuenta cupos.
        var createResponse = await visitor.PostAsJsonAsync("/api/reservations", new CreateReservationRequest(
            museum.SessionId, [new ReservationItemRequest(museum.AdultTypeId, 2), new ReservationItemRequest(museum.ChildTypeId, 1)]), Json);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var reservation = (await createResponse.Content.ReadFromJsonAsync<ReservationDto>(Json))!;
        Assert.Equal(ReservationStatus.Pending, reservation.Status);
        Assert.Equal(75m, reservation.TotalAmount);
        Assert.Equal(3, reservation.TotalQuantity);
        Assert.NotNull(reservation.ExpiresAt);

        var afterReserve = await factory.CreateClient().GetFromJsonAsync<SessionDto>($"/api/sessions/{museum.SessionId}", Json);
        Assert.Equal(2, afterReserve!.AvailableCapacity);

        // Pago rechazado y luego aprobado.
        var rejected = await (await visitor.PostAsJsonAsync($"/api/reservations/{reservation.Id}/payments", new PayReservationRequest("Yape", SimulateRejection: true), Json))
            .Content.ReadFromJsonAsync<ReservationDto>(Json);
        Assert.Equal(PaymentStatus.Rejected, rejected!.PaymentStatus);
        Assert.Equal(ReservationStatus.Pending, rejected.Status);

        var payResponse = await visitor.PostAsJsonAsync($"/api/reservations/{reservation.Id}/payments", new PayReservationRequest("Yape"), Json);
        payResponse.EnsureSuccessStatusCode();
        var paid = (await payResponse.Content.ReadFromJsonAsync<ReservationDto>(Json))!;
        Assert.Equal(ReservationStatus.Confirmed, paid.Status);
        Assert.Equal(PaymentStatus.Approved, paid.Payment!.Status);
        Assert.Equal("Yape", paid.Payment.Method);

        // Se emite un boleto por unidad reservada.
        var tickets = await visitor.GetFromJsonAsync<PagedResult<TicketDto>>("/api/tickets/mine", Json);
        Assert.Equal(3, tickets!.TotalCount);
        Assert.Equal(2, tickets.Items.Count(ticket => ticket.TicketTypeName == "Adulto"));

        // Validación en acceso: aceptada una vez y luego "ya utilizada".
        var code = tickets.Items[0].Code;
        var first = await (await admin.PostAsJsonAsync("/api/admin/tickets/validate", new ValidateTicketRequest(code.ToLowerInvariant(), "Puerta principal"), Json))
            .Content.ReadFromJsonAsync<TicketValidationDto>(Json);
        var second = await (await admin.PostAsJsonAsync("/api/admin/tickets/validate", new ValidateTicketRequest(code, null), Json))
            .Content.ReadFromJsonAsync<TicketValidationDto>(Json);
        Assert.Equal(TicketScanResult.Accepted, first!.Result);
        Assert.Equal(TicketStatus.Used, first.Ticket.Status);
        Assert.Equal(TicketScanResult.AlreadyUsed, second!.Result);

        var scans = await admin.GetFromJsonAsync<List<TicketScanDto>>($"/api/admin/tickets/{code}/scans", Json);
        Assert.Equal(2, scans!.Count);
    }

    [Fact]
    public async Task Reservation_beyond_capacity_is_rejected_with_conflict()
    {
        var admin = await factory.CreateAdminClientAsync();
        var museum = await TestCatalog.CreateAsync(admin, capacity: 3);
        var (visitor, _) = await factory.CreateVisitorAsync();

        var first = await visitor.PostAsJsonAsync("/api/reservations", new CreateReservationRequest(museum.SessionId, [new ReservationItemRequest(museum.AdultTypeId, 2)]), Json);
        var second = await visitor.PostAsJsonAsync("/api/reservations", new CreateReservationRequest(museum.SessionId, [new ReservationItemRequest(museum.AdultTypeId, 2)]), Json);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        var problem = await second.Content.ReadFromJsonAsync<Dictionary<string, object>>(Json);
        Assert.Equal("session.insufficient_capacity", problem!["code"].ToString());
    }

    [Fact]
    public async Task Concurrent_reservations_never_oversell_the_session()
    {
        const int capacity = 5;
        var admin = await factory.CreateAdminClientAsync();
        var museum = await TestCatalog.CreateAsync(admin, capacity: capacity);
        var visitors = await Task.WhenAll(Enumerable.Range(0, 12).Select(_ => factory.CreateVisitorAsync()));

        var responses = await Task.WhenAll(visitors.Select(visitor => visitor.Client.PostAsJsonAsync("/api/reservations",
            new CreateReservationRequest(museum.SessionId, [new ReservationItemRequest(museum.AdultTypeId, 1)]), Json)));

        Assert.Equal(capacity, responses.Count(response => response.StatusCode == HttpStatusCode.Created));
        Assert.All(responses.Where(response => response.StatusCode != HttpStatusCode.Created),
            response => Assert.Equal(HttpStatusCode.Conflict, response.StatusCode));

        var session = await factory.CreateClient().GetFromJsonAsync<SessionDto>($"/api/sessions/{museum.SessionId}", Json);
        Assert.Equal(capacity, session!.ReservedCapacity);
        Assert.Equal(0, session.AvailableCapacity);
    }

    [Fact]
    public async Task Last_available_ticket_is_assigned_to_only_one_concurrent_visitor()
    {
        var admin = await factory.CreateAdminClientAsync();
        var museum = await TestCatalog.CreateAsync(admin, capacity: 1);
        var visitors = await Task.WhenAll(factory.CreateVisitorAsync(), factory.CreateVisitorAsync());

        var responses = await Task.WhenAll(visitors.Select(visitor => visitor.Client.PostAsJsonAsync("/api/reservations",
            new CreateReservationRequest(museum.SessionId, [new ReservationItemRequest(museum.AdultTypeId, 1)]), Json)));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        var rejected = Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Conflict);
        var problem = await rejected.Content.ReadFromJsonAsync<Dictionary<string, object>>(Json);
        Assert.Equal("session.insufficient_capacity", problem!["code"].ToString());

        var session = await factory.CreateClient().GetFromJsonAsync<SessionDto>($"/api/sessions/{museum.SessionId}", Json);
        Assert.Equal(1, session!.ReservedCapacity);
        Assert.Equal(0, session.AvailableCapacity);
    }

    [Fact]
    public async Task Free_reservation_is_confirmed_and_issues_tickets_without_payment()
    {
        var admin = await factory.CreateAdminClientAsync();
        var museum = await TestCatalog.CreateAsync(admin, adultPrice: 30m, childPrice: 15m, museumType: MuseumType.National);
        var (visitor, _) = await factory.CreateVisitorAsync();

        var publicSession = await factory.CreateClient().GetFromJsonAsync<SessionDto>($"/api/sessions/{museum.SessionId}", Json);
        Assert.All(publicSession!.Prices, price => Assert.Equal(0m, price.Amount));

        var response = await visitor.PostAsJsonAsync("/api/reservations", new CreateReservationRequest(museum.SessionId, [new ReservationItemRequest(museum.ChildTypeId, 2)]), Json);
        var reservation = (await response.Content.ReadFromJsonAsync<ReservationDto>(Json))!;

        Assert.Equal(ReservationStatus.Confirmed, reservation.Status);
        Assert.Equal(0m, reservation.TotalAmount);
        Assert.Equal(PaymentStatus.NotRequired, reservation.PaymentStatus);
        Assert.Null(reservation.Payment);

        var tickets = await visitor.GetFromJsonAsync<PagedResult<TicketDto>>($"/api/tickets/mine?reservationId={reservation.Id}", Json);
        Assert.Equal(2, tickets!.TotalCount);
    }

    [Fact]
    public async Task Cancelling_returns_capacity_and_cancels_tickets()
    {
        var admin = await factory.CreateAdminClientAsync();
        var museum = await TestCatalog.CreateAsync(admin, adultPrice: 0m, capacity: 4);
        var (visitor, _) = await factory.CreateVisitorAsync();

        var reservation = (await (await visitor.PostAsJsonAsync("/api/reservations",
            new CreateReservationRequest(museum.SessionId, [new ReservationItemRequest(museum.AdultTypeId, 3)]), Json))
            .Content.ReadFromJsonAsync<ReservationDto>(Json))!;

        var cancelled = await (await visitor.PostAsync($"/api/reservations/{reservation.Id}/cancel", null)).Content.ReadFromJsonAsync<ReservationDto>(Json);

        Assert.Equal(ReservationStatus.Cancelled, cancelled!.Status);
        var session = await factory.CreateClient().GetFromJsonAsync<SessionDto>($"/api/sessions/{museum.SessionId}", Json);
        Assert.Equal(4, session!.AvailableCapacity);
        var tickets = await visitor.GetFromJsonAsync<PagedResult<TicketDto>>($"/api/tickets/mine?reservationId={reservation.Id}", Json);
        Assert.All(tickets!.Items, ticket => Assert.Equal(TicketStatus.Cancelled, ticket.Status));
    }

    [Fact]
    public async Task Expired_pending_reservations_release_their_capacity()
    {
        var admin = await factory.CreateAdminClientAsync();
        var museum = await TestCatalog.CreateAsync(admin, capacity: 4);
        var (visitor, _) = await factory.CreateVisitorAsync();

        var reservation = (await (await visitor.PostAsJsonAsync("/api/reservations",
            new CreateReservationRequest(museum.SessionId, [new ReservationItemRequest(museum.AdultTypeId, 3)]), Json))
            .Content.ReadFromJsonAsync<ReservationDto>(Json))!;

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<RikuDbContext>();
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE Reservations SET ExpiresAt = DATEADD(minute, -1, SYSUTCDATETIME()) WHERE Id = {reservation.Id}");
            var expired = await scope.ServiceProvider.GetRequiredService<ReservationService>().ExpireDueAsync(100, CancellationToken.None);
            Assert.True(expired >= 1);
        }

        var current = await visitor.GetFromJsonAsync<ReservationDto>($"/api/reservations/{reservation.Id}", Json);
        Assert.Equal(ReservationStatus.Expired, current!.Status);

        var payment = await visitor.PostAsJsonAsync($"/api/reservations/{reservation.Id}/payments", new PayReservationRequest("Yape"), Json);
        Assert.Equal(HttpStatusCode.Conflict, payment.StatusCode);

        var session = await factory.CreateClient().GetFromJsonAsync<SessionDto>($"/api/sessions/{museum.SessionId}", Json);
        Assert.Equal(4, session!.AvailableCapacity);
    }

    [Fact]
    public async Task Visitor_cannot_read_another_visitors_reservation()
    {
        var admin = await factory.CreateAdminClientAsync();
        var museum = await TestCatalog.CreateAsync(admin);
        var (owner, _) = await factory.CreateVisitorAsync();
        var (stranger, _) = await factory.CreateVisitorAsync();

        var reservation = (await (await owner.PostAsJsonAsync("/api/reservations",
            new CreateReservationRequest(museum.SessionId, [new ReservationItemRequest(museum.AdultTypeId, 1)]), Json))
            .Content.ReadFromJsonAsync<ReservationDto>(Json))!;

        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"/api/reservations/{reservation.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PostAsync($"/api/reservations/{reservation.Id}/cancel", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/api/admin/reservations/{reservation.Id}")).StatusCode);
    }

    [Fact]
    public async Task Stripe_checkout_is_reported_as_unavailable_without_secrets_and_yape_remains_available()
    {
        var (visitor, _) = await factory.CreateVisitorAsync();

        var methods = await visitor.GetFromJsonAsync<PaymentMethodsDto>("/api/reservations/payment-methods", Json);
        Assert.NotNull(methods);
        Assert.False(methods!.StripeAvailable);
        Assert.True(methods.YapeAvailable);
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync("/api/reservations/payment-methods")).StatusCode);
    }
}
