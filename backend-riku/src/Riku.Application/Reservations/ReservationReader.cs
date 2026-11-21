using Microsoft.EntityFrameworkCore;
using Riku.Application.Abstractions;
using Riku.Application.Common;
using Riku.Domain.Reservations;

namespace Riku.Application.Reservations;

/// <summary>Proyecciones de lectura de reservas con datos de sesión, museo y visitante.</summary>
public sealed class ReservationReader(IRikuDbContext db)
{
    public async Task<ReservationDto?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var page = await ListAsync(new ReservationQuery(PageSize: 1), null, id, cancellationToken);
        return page.Items.FirstOrDefault();
    }

    public async Task<PagedResult<ReservationDto>> ListAsync(ReservationQuery query, Guid? userId, Guid? reservationId, CancellationToken cancellationToken)
    {
        var rows =
            from reservation in db.Reservations.AsNoTracking()
            join session in db.VisitSessions on reservation.VisitSessionId equals session.Id
            join museum in db.Museums on session.MuseumId equals museum.Id
            join user in db.Users on reservation.UserId equals user.Id
            select new ReservationRow
            {
                Id = reservation.Id,
                Code = reservation.Code,
                Status = reservation.Status,
                MuseumId = museum.Id,
                MuseumName = museum.Name,
                VisitSessionId = session.Id,
                VisitDate = session.VisitDate,
                StartsAt = session.StartsAt,
                EndsAt = session.EndsAt,
                TotalAmount = reservation.TotalAmount,
                Currency = reservation.Currency,
                ExpiresAt = reservation.ExpiresAt,
                CreatedAt = reservation.CreatedAt,
                ConfirmedAt = reservation.ConfirmedAt,
                CancelledAt = reservation.CancelledAt,
                UserId = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email
            };

        if (reservationId is { } id)
        {
            rows = rows.Where(row => row.Id == id);
        }

        if (userId is { } owner)
        {
            rows = rows.Where(row => row.UserId == owner);
        }

        if (query.Status is { } status)
        {
            rows = rows.Where(row => row.Status == status);
        }

        if (query.MuseumId is { } museumId)
        {
            rows = rows.Where(row => row.MuseumId == museumId);
        }

        if (query.VisitSessionId is { } sessionId)
        {
            rows = rows.Where(row => row.VisitSessionId == sessionId);
        }

        if (query.VisitFrom is { } from)
        {
            rows = rows.Where(row => row.VisitDate >= from);
        }

        if (query.VisitTo is { } to)
        {
            rows = rows.Where(row => row.VisitDate <= to);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            rows = rows.Where(row => row.Code.Contains(search) || row.Email.Contains(search) || row.LastName.Contains(search) || row.MuseumName.Contains(search));
        }

        var page = await rows
            .OrderByDescending(row => row.CreatedAt)
            .ToPagedResultAsync(new PageRequest(query.Page, query.PageSize), cancellationToken);

        var ids = page.Items.Select(row => row.Id).ToList();

        var items = await (
                from item in db.ReservationItems.AsNoTracking()
                join type in db.TicketTypes on item.TicketTypeId equals type.Id
                where ids.Contains(item.ReservationId)
                orderby type.Name
                select new { item.ReservationId, Dto = new ReservationItemDto(item.Id, item.TicketTypeId, type.Name, item.Quantity, item.UnitPrice, item.Subtotal) })
            .ToListAsync(cancellationToken);

        var payments = await db.Payments.AsNoTracking()
            .Where(payment => ids.Contains(payment.ReservationId))
            .ToListAsync(cancellationToken);

        return page.Map(row =>
        {
            var rowItems = items.Where(item => item.ReservationId == row.Id).Select(item => item.Dto).ToList();
            var payment = payments.FirstOrDefault(item => item.ReservationId == row.Id);
            var paymentStatus = payment?.Status ?? (row.TotalAmount == 0m ? PaymentStatus.NotRequired : PaymentStatus.Pending);

            return new ReservationDto(
                row.Id,
                row.Code,
                row.Status,
                row.MuseumId,
                row.MuseumName,
                row.VisitSessionId,
                row.VisitDate,
                row.StartsAt,
                row.EndsAt,
                rowItems.Sum(item => item.Quantity),
                row.TotalAmount,
                row.Currency,
                paymentStatus,
                row.ExpiresAt,
                row.CreatedAt,
                row.ConfirmedAt,
                row.CancelledAt,
                new ReservationVisitorDto(row.UserId, $"{row.FirstName} {row.LastName}".Trim(), row.Email),
                rowItems,
                payment is null
                    ? null
                    : new PaymentDto(payment.Id, payment.Method, payment.Status, payment.Amount, payment.Currency, payment.Reference, payment.PaidAt, payment.CreatedAt));
        });
    }

    private sealed class ReservationRow
    {
        public Guid Id { get; init; }
        public string Code { get; init; } = string.Empty;
        public ReservationStatus Status { get; init; }
        public Guid MuseumId { get; init; }
        public string MuseumName { get; init; } = string.Empty;
        public Guid VisitSessionId { get; init; }
        public DateOnly VisitDate { get; init; }
        public TimeOnly StartsAt { get; init; }
        public TimeOnly EndsAt { get; init; }
        public decimal TotalAmount { get; init; }
        public string Currency { get; init; } = string.Empty;
        public DateTime? ExpiresAt { get; init; }
        public DateTime CreatedAt { get; init; }
        public DateTime? ConfirmedAt { get; init; }
        public DateTime? CancelledAt { get; init; }
        public Guid UserId { get; init; }
        public string FirstName { get; init; } = string.Empty;
        public string LastName { get; init; } = string.Empty;
        public string Email { get; init; } = string.Empty;
    }
}
