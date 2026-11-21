using Riku.Domain.Common;

namespace Riku.Domain.Scheduling;

public sealed class TicketType
{
    public const string DefaultCurrency = "PEN";

    private readonly List<TicketPrice> _prices = [];

    private TicketType()
    {
    }

    public Guid Id { get; private set; }
    public Guid MuseumId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public short? MinAge { get; private set; }
    public short? MaxAge { get; private set; }
    public bool IsActive { get; private set; }

    public IReadOnlyCollection<TicketPrice> Prices => _prices;

    public static Result<TicketType> Create(Guid museumId, string name, string description, short? minAge, short? maxAge)
    {
        var ticketType = new TicketType { Id = Guid.NewGuid(), MuseumId = museumId, IsActive = true };
        var update = ticketType.Update(name, description, minAge, maxAge, true);
        return update.IsSuccess ? ticketType : update.Error!;
    }

    public Result Update(string name, string description, short? minAge, short? maxAge, bool isActive)
    {
        if (minAge is < 0 || maxAge is < 0 || (minAge is not null && maxAge is not null && minAge > maxAge))
        {
            return Error.Validation("ticket_type.invalid_age_range", "El rango de edades no es válido.");
        }

        Name = name.Trim();
        Description = description.Trim();
        MinAge = minAge;
        MaxAge = maxAge;
        IsActive = isActive;
        return Result.Success();
    }

    /// <summary>
    /// Registra un nuevo precio. Un precio vigente sin fecha de fin se cierra el día anterior
    /// al inicio del nuevo, manteniendo el historial sin solapamientos.
    /// </summary>
    public Result<TicketPrice> AddPrice(decimal amount, string currency, DateOnly validFrom, DateOnly? validTo)
    {
        if (amount < 0)
        {
            return Error.Validation("ticket_price.negative", "El precio no puede ser negativo.");
        }

        if (validTo is not null && validTo < validFrom)
        {
            return Error.Validation("ticket_price.invalid_range", "La fecha de fin debe ser igual o posterior a la fecha de inicio.");
        }

        var normalizedCurrency = currency.Trim().ToUpperInvariant();
        if (normalizedCurrency.Length != 3)
        {
            return Error.Validation("ticket_price.invalid_currency", "La moneda debe usar el código ISO de 3 letras.");
        }

        foreach (var open in _prices.Where(price => price.IsActive && price.ValidTo is null && price.ValidFrom < validFrom))
        {
            open.Close(validFrom.AddDays(-1));
        }

        var overlaps = _prices.Any(price => price.IsActive && price.Overlaps(validFrom, validTo));
        if (overlaps)
        {
            return Error.Conflict("ticket_price.overlap", "Ya existe un precio activo para ese periodo.");
        }

        var created = new TicketPrice(Id, Math.Round(amount, 2), normalizedCurrency, validFrom, validTo);
        _prices.Add(created);
        return created;
    }

    public Result DeactivatePrice(Guid priceId)
    {
        var price = _prices.FirstOrDefault(item => item.Id == priceId);
        if (price is null)
        {
            return Error.NotFound("ticket_price.not_found", "El precio no existe para este tipo de entrada.");
        }

        price.Deactivate();
        return Result.Success();
    }

    /// <summary>Precio aplicable a una fecha de visita, o null si no hay tarifa vigente.</summary>
    public TicketPrice? ResolvePrice(DateOnly visitDate) => _prices
        .Where(price => price.AppliesTo(visitDate))
        .OrderByDescending(price => price.ValidFrom)
        .FirstOrDefault();
}

public sealed class TicketPrice
{
    private TicketPrice()
    {
    }

    internal TicketPrice(Guid ticketTypeId, decimal amount, string currency, DateOnly validFrom, DateOnly? validTo)
    {
        Id = Guid.NewGuid();
        TicketTypeId = ticketTypeId;
        Amount = amount;
        Currency = currency;
        ValidFrom = validFrom;
        ValidTo = validTo;
        IsActive = true;
    }

    public Guid Id { get; private set; }
    public Guid TicketTypeId { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = TicketType.DefaultCurrency;
    public DateOnly ValidFrom { get; private set; }
    public DateOnly? ValidTo { get; private set; }
    public bool IsActive { get; private set; }

    public bool AppliesTo(DateOnly date) => IsActive && ValidFrom <= date && (ValidTo is null || ValidTo >= date);

    internal bool Overlaps(DateOnly from, DateOnly? to)
    {
        var thisEnd = ValidTo ?? DateOnly.MaxValue;
        var otherEnd = to ?? DateOnly.MaxValue;
        return ValidFrom <= otherEnd && from <= thisEnd;
    }

    internal void Close(DateOnly validTo) => ValidTo = validTo;

    internal void Deactivate() => IsActive = false;
}
