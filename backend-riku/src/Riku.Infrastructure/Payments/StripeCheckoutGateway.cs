using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Riku.Application.Common;
using Riku.Application.Reservations;
using Stripe;
using Stripe.Checkout;

namespace Riku.Infrastructure.Payments;

/// <summary>Adaptador de Stripe Checkout en modo de prueba o producción según la clave configurada.</summary>
public sealed class StripeCheckoutGateway(
    IOptions<StripeOptions> options,
    ILogger<StripeCheckoutGateway> logger) : IStripeCheckoutGateway
{
    private readonly StripeOptions _options = options.Value;

    public bool IsAvailable => _options.Enabled
        && !string.IsNullOrWhiteSpace(_options.SecretKey)
        && !string.IsNullOrWhiteSpace(_options.WebhookSecret);

    public async Task<StripeCheckoutSession> CreateAsync(StripeCheckoutRequest request, CancellationToken cancellationToken)
    {
        if (!IsAvailable)
        {
            throw new InvalidOperationException("Stripe no está configurado en este entorno.");
        }

        var baseUrl = _options.FrontendBaseUrl.TrimEnd('/');
        var client = new StripeClient(_options.SecretKey);
        var service = new SessionService(client);
        var amountInCents = decimal.ToInt64(decimal.Round(request.Amount * 100m, 0, MidpointRounding.AwayFromZero));
        var session = await service.CreateAsync(new SessionCreateOptions
        {
            Mode = "payment",
            CustomerEmail = request.CustomerEmail,
            ClientReferenceId = request.ReservationId.ToString(),
            SuccessUrl = $"{baseUrl}/checkout/resultado?reservation={request.ReservationId}&stripe_session_id={{CHECKOUT_SESSION_ID}}",
            CancelUrl = $"{baseUrl}/checkout/resultado?reservation={request.ReservationId}&stripe=cancelled",
            Metadata = new Dictionary<string, string>
            {
                ["reservation_id"] = request.ReservationId.ToString(),
                ["reservation_code"] = request.ReservationCode
            },
            LineItems =
            [
                new SessionLineItemOptions
                {
                    Quantity = 1,
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        Currency = request.Currency.ToLowerInvariant(),
                        UnitAmount = amountInCents,
                        ProductData = new SessionLineItemPriceDataProductDataOptions
                        {
                            Name = $"Reserva Riku {request.ReservationCode}"
                        }
                    }
                }
            ]
        }, cancellationToken: cancellationToken);

        if (string.IsNullOrWhiteSpace(session.Url) || string.IsNullOrWhiteSpace(session.Id))
        {
            throw new InvalidOperationException("Stripe no devolvió una sesión de checkout válida.");
        }

        logger.LogInformation("Checkout Stripe {StripeSession} creado para reserva {ReservationCode}.", session.Id, request.ReservationCode);
        return new StripeCheckoutSession(session.Url, session.Id);
    }

    public bool TryReadCompletedEvent(string payload, string signature, out Guid reservationId, out string reference)
    {
        reservationId = Guid.Empty;
        reference = string.Empty;

        if (!IsAvailable || string.IsNullOrWhiteSpace(signature))
        {
            return false;
        }

        Event stripeEvent;
        try
        {
            stripeEvent = EventUtility.ConstructEvent(payload, signature, _options.WebhookSecret);
        }
        catch (StripeException exception)
        {
            logger.LogWarning(exception, "Webhook Stripe rechazado por firma no válida.");
            return false;
        }

        if (stripeEvent.Type != "checkout.session.completed" || stripeEvent.Data.Object is not Session session || session.PaymentStatus != "paid")
        {
            return true;
        }

        var rawId = session.ClientReferenceId ?? session.Metadata.GetValueOrDefault("reservation_id");
        if (!Guid.TryParse(rawId, out reservationId) || string.IsNullOrWhiteSpace(session.Id))
        {
            return false;
        }

        reference = session.Id;
        return true;
    }
}
