using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using Riku.Application.Abstractions;

namespace Riku.Infrastructure.Common;

public sealed class RikuOptions
{
    public const string SectionName = "Riku";

    /// <summary>Zona horaria IANA de los museos. Define la fecha local de sesiones y validaciones.</summary>
    public string TimeZone { get; set; } = "America/Lima";
}

public sealed class SystemClock : IClock
{
    private readonly TimeProvider _timeProvider;
    private readonly TimeZoneInfo _timeZone;

    public SystemClock(TimeProvider timeProvider, IOptions<RikuOptions> options)
    {
        _timeProvider = timeProvider;
        _timeZone = TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZone);
    }

    public DateTime UtcNow => _timeProvider.GetUtcNow().UtcDateTime;

    public DateTime LocalNow => TimeZoneInfo.ConvertTimeFromUtc(UtcNow, _timeZone);

    public DateOnly LocalToday => DateOnly.FromDateTime(LocalNow);
}

/// <summary>Códigos aleatorios criptográficos sin caracteres ambiguos (0/O, 1/I).</summary>
public sealed class CodeGenerator : ICodeGenerator
{
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public string NewReservationCode() => "RIKU-" + Random(8);

    public string NewTicketCode() => "RK-" + Random(10);

    public string NewPaymentReference() => "SIM-" + Random(14);

    private static string Random(int length) => RandomNumberGenerator.GetString(Alphabet, length);
}
