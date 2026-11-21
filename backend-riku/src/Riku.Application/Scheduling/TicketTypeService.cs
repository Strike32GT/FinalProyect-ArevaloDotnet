using Microsoft.EntityFrameworkCore;
using Riku.Application.Abstractions;
using Riku.Domain.Common;
using Riku.Domain.Scheduling;

namespace Riku.Application.Scheduling;

/// <summary>Tipos de entrada por museo e historial de tarifas.</summary>
public sealed class TicketTypeService(IRikuDbContext db, IClock clock)
{
    public async Task<Result<IReadOnlyList<TicketTypeDto>>> ListAsync(Guid museumId, DateOnly? date, bool includeInactive, CancellationToken cancellationToken)
    {
        var museumExists = await db.Museums.AnyAsync(museum => museum.Id == museumId && (includeInactive || museum.IsActive), cancellationToken);
        if (!museumExists)
        {
            return Error.NotFound("museum.not_found", "El museo no existe.");
        }

        var types = await db.TicketTypes.AsNoTracking()
            .Include(type => type.Prices)
            .Where(type => type.MuseumId == museumId && (includeInactive || type.IsActive))
            .OrderBy(type => type.Name)
            .ToListAsync(cancellationToken);

        var referenceDate = date ?? clock.LocalToday;
        return types.Select(type => TicketTypeDto.From(type, referenceDate, includeInactive)).ToList();
    }

    public async Task<Result<TicketTypeDto>> CreateAsync(Guid museumId, CreateTicketTypeRequest request, CancellationToken cancellationToken)
    {
        if (!await db.Museums.AnyAsync(museum => museum.Id == museumId, cancellationToken))
        {
            return Error.NotFound("museum.not_found", "El museo no existe.");
        }

        if (await db.TicketTypes.AnyAsync(type => type.MuseumId == museumId && type.Name == request.Name.Trim(), cancellationToken))
        {
            return Error.Conflict("ticket_type.duplicated", "El museo ya tiene un tipo de entrada con ese nombre.");
        }

        var created = TicketType.Create(museumId, request.Name, request.Description ?? string.Empty, request.MinAge, request.MaxAge);
        if (created.IsFailure)
        {
            return created.Error!;
        }

        var ticketType = created.Value;
        if (request.InitialPrice is { } amount)
        {
            var price = ticketType.AddPrice(amount, request.Currency ?? TicketType.DefaultCurrency, request.PriceValidFrom ?? clock.LocalToday, null);
            if (price.IsFailure)
            {
                return price.Error!;
            }
        }

        db.TicketTypes.Add(ticketType);
        await db.SaveChangesAsync(cancellationToken);
        return TicketTypeDto.From(ticketType, clock.LocalToday, true);
    }

    public async Task<Result<TicketTypeDto>> UpdateAsync(Guid id, UpdateTicketTypeRequest request, CancellationToken cancellationToken)
    {
        var ticketType = await LoadAsync(id, cancellationToken);
        if (ticketType is null)
        {
            return NotFound();
        }

        if (await db.TicketTypes.AnyAsync(type => type.MuseumId == ticketType.MuseumId && type.Id != id && type.Name == request.Name.Trim(), cancellationToken))
        {
            return Error.Conflict("ticket_type.duplicated", "El museo ya tiene un tipo de entrada con ese nombre.");
        }

        var update = ticketType.Update(request.Name, request.Description ?? string.Empty, request.MinAge, request.MaxAge, request.IsActive);
        if (update.IsFailure)
        {
            return update.Error!;
        }

        await db.SaveChangesAsync(cancellationToken);
        return TicketTypeDto.From(ticketType, clock.LocalToday, true);
    }

    public async Task<Result<TicketTypeDto>> AddPriceAsync(Guid id, AddTicketPriceRequest request, CancellationToken cancellationToken)
    {
        var ticketType = await LoadAsync(id, cancellationToken);
        if (ticketType is null)
        {
            return NotFound();
        }

        var price = ticketType.AddPrice(request.Amount, request.Currency ?? TicketType.DefaultCurrency, request.ValidFrom, request.ValidTo);
        if (price.IsFailure)
        {
            return price.Error!;
        }

        db.TicketPrices.Add(price.Value);
        await db.SaveChangesAsync(cancellationToken);
        return TicketTypeDto.From(ticketType, clock.LocalToday, true);
    }

    public async Task<Result> DeactivatePriceAsync(Guid id, Guid priceId, CancellationToken cancellationToken)
    {
        var ticketType = await LoadAsync(id, cancellationToken);
        if (ticketType is null)
        {
            return NotFound();
        }

        var result = ticketType.DeactivatePrice(priceId);
        if (result.IsSuccess)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        return result;
    }

    private Task<TicketType?> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        db.TicketTypes.Include(type => type.Prices).FirstOrDefaultAsync(type => type.Id == id, cancellationToken);

    private static Error NotFound() => Error.NotFound("ticket_type.not_found", "El tipo de entrada no existe.");
}
