using System.ComponentModel.DataAnnotations;
using Riku.Domain.Scheduling;

namespace Riku.Application.Scheduling;

public sealed record SessionQuery(
    Guid? MuseumId = null,
    DateOnly? From = null,
    DateOnly? To = null,
    VisitSessionStatus? Status = null,
    bool OnlyAvailable = false,
    int Page = 1,
    int PageSize = 20);

public sealed record CreateSessionRequest(
    [Required] Guid MuseumId,
    [Required] DateOnly VisitDate,
    [Required] TimeOnly StartsAt,
    [Required] TimeOnly EndsAt,
    [Range(1, VisitSession.MaxCapacity)] int Capacity);

public sealed record UpdateSessionRequest(
    [Required] DateOnly VisitDate,
    [Required] TimeOnly StartsAt,
    [Required] TimeOnly EndsAt,
    [Range(1, VisitSession.MaxCapacity)] int Capacity,
    VisitSessionStatus Status);

public sealed record SessionPriceDto(Guid TicketTypeId, string TicketTypeName, decimal Amount, string Currency);

public sealed record SessionDto(
    Guid Id,
    Guid MuseumId,
    string MuseumName,
    DateOnly VisitDate,
    TimeOnly StartsAt,
    TimeOnly EndsAt,
    int Capacity,
    int ReservedCapacity,
    int AvailableCapacity,
    VisitSessionStatus Status,
    bool IsBookable,
    IReadOnlyList<SessionPriceDto> Prices);

public sealed record CreateTicketTypeRequest(
    [Required, MaxLength(100)] string Name,
    [MaxLength(250)] string? Description,
    [Range(0, 150)] short? MinAge,
    [Range(0, 150)] short? MaxAge,
    [Range(0, 100000)] decimal? InitialPrice,
    [StringLength(3, MinimumLength = 3)] string? Currency,
    DateOnly? PriceValidFrom);

public sealed record UpdateTicketTypeRequest(
    [Required, MaxLength(100)] string Name,
    [MaxLength(250)] string? Description,
    [Range(0, 150)] short? MinAge,
    [Range(0, 150)] short? MaxAge,
    bool IsActive);

public sealed record AddTicketPriceRequest(
    [Range(0, 100000)] decimal Amount,
    [StringLength(3, MinimumLength = 3)] string? Currency,
    [Required] DateOnly ValidFrom,
    DateOnly? ValidTo);

public sealed record TicketPriceDto(Guid Id, decimal Amount, string Currency, DateOnly ValidFrom, DateOnly? ValidTo, bool IsActive);

public sealed record TicketTypeDto(
    Guid Id,
    Guid MuseumId,
    string Name,
    string Description,
    short? MinAge,
    short? MaxAge,
    bool IsActive,
    TicketPriceDto? CurrentPrice,
    IReadOnlyList<TicketPriceDto>? Prices)
{
    public static TicketTypeDto From(TicketType ticketType, DateOnly date, bool includeHistory)
    {
        var current = ticketType.ResolvePrice(date);
        return new TicketTypeDto(
            ticketType.Id,
            ticketType.MuseumId,
            ticketType.Name,
            ticketType.Description,
            ticketType.MinAge,
            ticketType.MaxAge,
            ticketType.IsActive,
            current is null ? null : ToDto(current),
            includeHistory ? ticketType.Prices.OrderByDescending(price => price.ValidFrom).Select(ToDto).ToList() : null);
    }

    private static TicketPriceDto ToDto(TicketPrice price) =>
        new(price.Id, price.Amount, price.Currency, price.ValidFrom, price.ValidTo, price.IsActive);
}

/// <summary>Línea solicitada al reservar: tipo de entrada y cantidad.</summary>
public sealed record BookingLineRequest(Guid TicketTypeId, int Quantity);

/// <summary>Línea con el precio vigente resuelto por Scheduling.</summary>
public sealed record BookedLine(Guid TicketTypeId, int Quantity, decimal UnitPrice);

public sealed record BookingQuote(Guid SessionId, Guid MuseumId, string Currency, IReadOnlyList<BookedLine> Lines);
