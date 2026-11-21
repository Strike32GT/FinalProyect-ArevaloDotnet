namespace Riku.Application.Abstractions;

/// <summary>Usuario autenticado de la solicitud actual.</summary>
public interface ICurrentUser
{
    Guid? UserId { get; }
    bool IsAuthenticated { get; }
    bool IsAdministrator { get; }
}

/// <summary>Reloj del sistema. Las marcas se guardan en UTC y las sesiones usan la hora local del museo.</summary>
public interface IClock
{
    DateTime UtcNow { get; }
    DateTime LocalNow { get; }
    DateOnly LocalToday { get; }
}

/// <summary>Genera códigos legibles y únicos para reservas, boletos y pagos simulados.</summary>
public interface ICodeGenerator
{
    string NewReservationCode();
    string NewTicketCode();
    string NewPaymentReference();
}
