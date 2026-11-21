using System.ComponentModel.DataAnnotations;
using Riku.Domain.Ticketing;

namespace Riku.Application.Ticketing;

public sealed record TicketQuery(TicketStatus? Status = null, string? Search = null, Guid? ReservationId = null, int Page = 1, int PageSize = 20);

public sealed record ValidateTicketRequest([Required, MaxLength(40)] string Code, [MaxLength(500)] string? Notes);

public sealed record TicketDto(
    Guid Id,
    string Code,
    TicketStatus Status,
    DateTime IssuedAt,
    DateTime? UsedAt,
    Guid ReservationId,
    string ReservationCode,
    Guid MuseumId,
    string MuseumName,
    DateOnly VisitDate,
    TimeOnly StartsAt,
    TimeOnly EndsAt,
    string TicketTypeName,
    string HolderName,
    string HolderEmail);

public sealed record TicketValidationDto(TicketScanResult Result, bool Accepted, string Message, DateTime ScannedAt, TicketDto Ticket);

public sealed record TicketScanDto(Guid Id, TicketScanResult Result, DateTime ScannedAt, Guid ScannedByUserId, string ScannedByName, string? Notes);
