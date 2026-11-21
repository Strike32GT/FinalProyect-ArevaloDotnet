using Microsoft.EntityFrameworkCore;
using Riku.Application.Abstractions;
using Riku.Application.Reservations;
using Riku.Domain.Reservations;
using Riku.Domain.Ticketing;

namespace Riku.Application.Ticketing;

/// <summary>Reacciona a los eventos de Reservations emitiendo o anulando boletos.</summary>
public sealed class TicketIssuer(IRikuDbContext db, ICodeGenerator codes, IClock clock) : IReservationEventHandler
{
    public async Task OnConfirmedAsync(Reservation reservation, CancellationToken cancellationToken)
    {
        var itemIds = reservation.Items.Select(item => item.Id).ToList();
        var alreadyIssued = await db.Tickets.AnyAsync(ticket => itemIds.Contains(ticket.ReservationItemId), cancellationToken);
        if (alreadyIssued)
        {
            return;
        }

        foreach (var item in reservation.Items)
        {
            for (var unit = 0; unit < item.Quantity; unit++)
            {
                db.Tickets.Add(Ticket.Issue(item.Id, codes.NewTicketCode(), clock.UtcNow));
            }
        }
    }

    public async Task OnCancelledAsync(Reservation reservation, CancellationToken cancellationToken)
    {
        var itemIds = reservation.Items.Select(item => item.Id).ToList();
        var tickets = await db.Tickets.Where(ticket => itemIds.Contains(ticket.ReservationItemId)).ToListAsync(cancellationToken);
        foreach (var ticket in tickets)
        {
            ticket.Cancel();
        }
    }
}
