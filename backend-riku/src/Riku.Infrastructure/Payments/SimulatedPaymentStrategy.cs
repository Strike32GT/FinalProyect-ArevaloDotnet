using Microsoft.Extensions.Logging;
using Riku.Application.Abstractions;
using Riku.Application.Reservations;

namespace Riku.Infrastructure.Payments;

/// <summary>
/// Pago simulado del MVP. Aprueba la operación salvo que el cliente solicite explícitamente
/// un rechazo para probar ese flujo. No recibe ni almacena datos de tarjetas.
/// </summary>
public sealed class SimulatedPaymentStrategy(ICodeGenerator codes, ILogger<SimulatedPaymentStrategy> logger) : IPaymentStrategy
{
    public Task<PaymentDecision> ProcessAsync(PaymentRequest request, CancellationToken cancellationToken)
    {
        var reference = codes.NewPaymentReference();
        var approved = !request.SimulateRejection;

        logger.LogInformation(
            "Pago simulado {Reference} de {Amount} {Currency} con {Method} para {ReservationCode}: {Result}.",
            reference,
            request.Amount,
            request.Currency,
            request.Method,
            request.ReservationCode,
            approved ? "aprobado" : "rechazado");

        var decision = approved
            ? new PaymentDecision(true, reference, "Pago simulado aprobado.")
            : new PaymentDecision(false, reference, "Pago simulado rechazado. Puedes intentar nuevamente.");

        return Task.FromResult(decision);
    }
}
