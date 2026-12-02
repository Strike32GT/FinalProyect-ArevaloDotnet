using Microsoft.EntityFrameworkCore;
using Riku.Application.Abstractions;
using Riku.Domain.Catalog;
using Riku.Domain.Common;
using Riku.Domain.Scheduling;

namespace Riku.Application.Scheduling;

/// <summary>
/// Contrato que Scheduling ofrece a Reservations: resuelve precios vigentes y descuenta o
/// devuelve cupos. Los cambios quedan en la unidad de trabajo del llamador, que confirma
/// la reserva y el cupo en una sola transacción protegida por <c>rowversion</c>.
/// </summary>
public interface ISessionBookingService
{
    Task<Result<BookingQuote>> ReserveAsync(Guid sessionId, IReadOnlyCollection<BookingLineRequest> lines, CancellationToken cancellationToken);

    Task ReleaseAsync(Guid sessionId, int quantity, CancellationToken cancellationToken);
}

public sealed class SessionBookingService(IRikuDbContext db, IClock clock) : ISessionBookingService
{
    public async Task<Result<BookingQuote>> ReserveAsync(Guid sessionId, IReadOnlyCollection<BookingLineRequest> lines, CancellationToken cancellationToken)
    {
        var session = await db.VisitSessions.FirstOrDefaultAsync(item => item.Id == sessionId, cancellationToken);
        if (session is null)
        {
            return Error.NotFound("session.not_found", "La sesión no existe.");
        }

        var museum = await db.Museums.AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == session.MuseumId && item.IsActive, cancellationToken);
        if (museum is null)
        {
            return Error.Conflict("museum.inactive", "El museo no está disponible para reservas.");
        }

        var requestedTypeIds = lines.Select(line => line.TicketTypeId).Distinct().ToList();
        var ticketTypes = await db.TicketTypes.AsNoTracking()
            .Include(type => type.Prices)
            .Where(type => requestedTypeIds.Contains(type.Id))
            .ToListAsync(cancellationToken);

        var booked = new List<BookedLine>();
        string? currency = null;

        foreach (var line in lines)
        {
            var ticketType = ticketTypes.FirstOrDefault(type => type.Id == line.TicketTypeId);
            if (ticketType is null || ticketType.MuseumId != session.MuseumId || !ticketType.IsActive)
            {
                return Error.Validation("reservation.invalid_ticket_type", "Uno de los tipos de entrada no está disponible para este museo.");
            }

            var price = ticketType.ResolvePrice(session.VisitDate);
            if (price is null)
            {
                return Error.Conflict("reservation.price_unavailable", $"La entrada '{ticketType.Name}' no tiene una tarifa vigente para la fecha de la sesión.");
            }

            if (currency is not null && currency != price.Currency)
            {
                return Error.Conflict("reservation.mixed_currency", "Las entradas de una reserva deben usar la misma moneda.");
            }

            currency = price.Currency;
            booked.Add(new BookedLine(ticketType.Id, line.Quantity, museum.MuseumType == MuseumType.National ? 0m : price.Amount));
        }

        var reserve = session.Reserve(booked.Sum(line => line.Quantity), clock.LocalNow);
        if (reserve.IsFailure)
        {
            return reserve.Error!;
        }

        return new BookingQuote(session.Id, session.MuseumId, currency ?? TicketType.DefaultCurrency, booked);
    }

    public async Task ReleaseAsync(Guid sessionId, int quantity, CancellationToken cancellationToken)
    {
        var session = await db.VisitSessions.FirstOrDefaultAsync(item => item.Id == sessionId, cancellationToken);
        session?.Release(quantity);
    }
}
