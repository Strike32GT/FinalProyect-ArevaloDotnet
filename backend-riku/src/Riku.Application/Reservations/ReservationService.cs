using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Riku.Application.Abstractions;
using Riku.Application.Common;
using Riku.Application.Scheduling;
using Riku.Domain.Common;
using Riku.Domain.Reservations;

namespace Riku.Application.Reservations;

/// <summary>Casos de uso de reserva: crear, pagar, cancelar, confirmar manualmente y expirar.</summary>
public sealed class ReservationService(
    IRikuDbContext db,
    ICurrentUser currentUser,
    ISessionBookingService booking,
    IPaymentStrategy paymentStrategy,
    IStripeCheckoutGateway paymentGateway,
    IEnumerable<IReservationEventHandler> eventHandlers,
    ReservationReader reader,
    ICodeGenerator codes,
    IClock clock,
    IOptions<ReservationOptions> options,
    ILogger<ReservationService> logger)
{
    private const int MaxConcurrencyAttempts = 3;

    public async Task<Result<ReservationDto>> CreateAsync(CreateReservationRequest request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return Error.Unauthorized("auth.required", "Inicia sesión para reservar.");
        }

        var lines = request.Items.Select(item => new BookingLineRequest(item.TicketTypeId, item.Quantity)).ToList();

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                var quote = await booking.ReserveAsync(request.VisitSessionId, lines, cancellationToken);
                if (quote.IsFailure)
                {
                    db.ChangeTracker.Clear();
                    return quote.Error!;
                }

                var created = Reservation.Create(
                    userId,
                    quote.Value.SessionId,
                    codes.NewReservationCode(),
                    quote.Value.Lines.Select(line => new ReservationLine(line.TicketTypeId, line.Quantity, line.UnitPrice)).ToList(),
                    quote.Value.Currency,
                    clock.UtcNow,
                    TimeSpan.FromMinutes(options.Value.PendingMinutes));

                if (created.IsFailure)
                {
                    db.ChangeTracker.Clear();
                    return created.Error!;
                }

                var reservation = created.Value;
                db.Reservations.Add(reservation);

                if (reservation.Status == ReservationStatus.Confirmed)
                {
                    await PublishConfirmedAsync(reservation, cancellationToken);
                }

                await db.SaveChangesAsync(cancellationToken);
                return (await reader.GetAsync(reservation.Id, cancellationToken))!;
            }
            catch (DbUpdateConcurrencyException) when (attempt < MaxConcurrencyAttempts)
            {
                logger.LogInformation("Conflicto de concurrencia al reservar la sesión {SessionId}; reintento {Attempt}.", request.VisitSessionId, attempt);
                db.ChangeTracker.Clear();
            }
            catch (DbUpdateConcurrencyException)
            {
                db.ChangeTracker.Clear();
                return SessionService.ConcurrencyError();
            }
        }
    }

    public async Task<Result<ReservationDto>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var reservation = await reader.GetAsync(id, cancellationToken);
        if (reservation is null || !CanAccess(reservation.Visitor.UserId))
        {
            return NotFound();
        }

        return reservation;
    }

    public async Task<Result<PagedResult<ReservationDto>>> ListMineAsync(ReservationQuery query, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return Error.Unauthorized("auth.required", "Inicia sesión para ver tus reservas.");
        }

        return await reader.ListAsync(query with { Search = null }, userId, null, cancellationToken);
    }

    public Task<PagedResult<ReservationDto>> ListForAdminAsync(ReservationQuery query, CancellationToken cancellationToken) =>
        reader.ListAsync(query, null, null, cancellationToken);

    public PaymentMethodsDto GetPaymentMethods() => new(paymentGateway.IsAvailable);

    public async Task<Result<StripeCheckoutDto>> BeginStripeCheckoutAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!paymentGateway.IsAvailable)
        {
            return Error.Validation("payment.stripe_unavailable", "Stripe no está configurado en este entorno. Usa Yape simulado.");
        }

        var reservation = await LoadAsync(id, cancellationToken);
        if (reservation is null || !CanAccess(reservation.UserId))
        {
            return NotFound();
        }

        if (reservation.IsFree || reservation.Status != ReservationStatus.Pending)
        {
            return Error.Conflict("payment.not_required", "Esta reserva no requiere un pago por Stripe.");
        }

        if (reservation.IsExpired(clock.UtcNow))
        {
            return Error.Conflict("reservation.expired", "La reserva venció. Vuelve a reservar para obtener cupos.");
        }

        var email = await db.Users.AsNoTracking()
            .Where(user => user.Id == reservation.UserId)
            .Select(user => user.Email)
            .SingleAsync(cancellationToken);
        var checkout = await paymentGateway.CreateAsync(new StripeCheckoutRequest(
            reservation.Id,
            reservation.Code,
            reservation.TotalAmount,
            reservation.Currency,
            email,
            reservation.ExpiresAt!.Value), cancellationToken);

        return new StripeCheckoutDto(reservation.Id, checkout.Url, reservation.ExpiresAt.Value);
    }

    public async Task<Result<ReservationDto>> PayAsync(Guid id, PayReservationRequest request, CancellationToken cancellationToken)
    {
        var method = PaymentMethods.All.FirstOrDefault(item => string.Equals(item, request.Method, StringComparison.OrdinalIgnoreCase));
        if (method is null || method is PaymentMethods.Manual or PaymentMethods.Stripe)
        {
            return Error.Validation("payment.invalid_method", "Método de pago no admitido. Usa Yape simulado o Stripe Checkout.");
        }

        var reservation = await LoadAsync(id, cancellationToken);
        if (reservation is null || !CanAccess(reservation.UserId))
        {
            return NotFound();
        }

        if (reservation.Status != ReservationStatus.Pending)
        {
            return Error.Conflict("reservation.not_pending", "Solo se pueden pagar reservas pendientes.");
        }

        if (reservation.IsExpired(clock.UtcNow))
        {
            return Error.Conflict("reservation.expired", "La reserva venció. Vuelve a reservar para obtener cupos.");
        }

        var decision = await paymentStrategy.ProcessAsync(
            new PaymentRequest(reservation.Id, reservation.Code, reservation.TotalAmount, reservation.Currency, method, request.SimulateRejection),
            cancellationToken);

        var payment = reservation.RegisterPayment(method, decision.Approved, decision.Reference, clock.UtcNow);
        if (payment.IsFailure)
        {
            return payment.Error!;
        }

        if (reservation.Status == ReservationStatus.Confirmed)
        {
            await PublishConfirmedAsync(reservation, cancellationToken);
        }

        var saved = await SaveAsync(cancellationToken);
        if (saved.IsFailure)
        {
            return saved.Error!;
        }

        logger.LogInformation("Pago Yape simulado {Reference} para la reserva {Code}: {Status}.", decision.Reference, reservation.Code, payment.Value.Status);
        return (await reader.GetAsync(id, cancellationToken))!;
    }

    /// <summary>Confirma una reserva luego de que el webhook de Stripe verificó su firma.</summary>
    public async Task<Result> ConfirmStripePaymentAsync(Guid id, string reference, CancellationToken cancellationToken)
    {
        var reservation = await LoadAsync(id, cancellationToken);
        if (reservation is null)
        {
            return NotFound();
        }

        if (reservation.Status == ReservationStatus.Confirmed
            && reservation.Payment is { Status: PaymentStatus.Approved, Method: PaymentMethods.Stripe, Reference: var existing }
            && string.Equals(existing, reference, StringComparison.Ordinal))
        {
            return Result.Success();
        }

        if (reservation.Status != ReservationStatus.Pending || reservation.IsExpired(clock.UtcNow))
        {
            return Error.Conflict("reservation.not_pending", "La reserva ya no está pendiente de pago.");
        }

        var payment = reservation.RegisterPayment(PaymentMethods.Stripe, true, reference, clock.UtcNow);
        if (payment.IsFailure)
        {
            return payment.Error!;
        }

        await PublishConfirmedAsync(reservation, cancellationToken);
        return await SaveAsync(cancellationToken);
    }

    public async Task<Result<ReservationDto>> CancelAsync(Guid id, CancellationToken cancellationToken)
    {
        var reservation = await LoadAsync(id, cancellationToken);
        if (reservation is null || !CanAccess(reservation.UserId))
        {
            return NotFound();
        }

        if (!currentUser.IsAdministrator)
        {
            var session = await db.VisitSessions.AsNoTracking().FirstAsync(item => item.Id == reservation.VisitSessionId, cancellationToken);
            if (session.HasStarted(clock.LocalNow))
            {
                return Error.Conflict("reservation.session_started", "No se puede cancelar una reserva cuya visita ya comenzó.");
            }
        }

        var wasConfirmed = reservation.Status == ReservationStatus.Confirmed;
        var cancel = reservation.Cancel(clock.UtcNow);
        if (cancel.IsFailure)
        {
            return cancel.Error!;
        }

        await booking.ReleaseAsync(reservation.VisitSessionId, reservation.TotalQuantity, cancellationToken);

        if (wasConfirmed)
        {
            foreach (var handler in eventHandlers)
            {
                await handler.OnCancelledAsync(reservation, cancellationToken);
            }
        }

        var saved = await SaveAsync(cancellationToken);
        if (saved.IsFailure)
        {
            return saved.Error!;
        }

        return (await reader.GetAsync(id, cancellationToken))!;
    }

    /// <summary>Confirmación administrativa, por ejemplo cuando el pago se recibió en ventanilla.</summary>
    public async Task<Result<ReservationDto>> ConfirmManuallyAsync(Guid id, CancellationToken cancellationToken)
    {
        var reservation = await LoadAsync(id, cancellationToken);
        if (reservation is null)
        {
            return NotFound();
        }

        var payment = reservation.RegisterPayment(PaymentMethods.Manual, true, codes.NewPaymentReference(), clock.UtcNow);
        if (payment.IsFailure)
        {
            return payment.Error!;
        }

        await PublishConfirmedAsync(reservation, cancellationToken);

        var saved = await SaveAsync(cancellationToken);
        if (saved.IsFailure)
        {
            return saved.Error!;
        }

        return (await reader.GetAsync(id, cancellationToken))!;
    }

    /// <summary>Vence reservas pendientes y devuelve sus cupos. Lo ejecuta el proceso en segundo plano.</summary>
    public async Task<int> ExpireDueAsync(int batchSize, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var due = await db.Reservations
            .Include(reservation => reservation.Items)
            .Where(reservation => reservation.Status == ReservationStatus.Pending && reservation.ExpiresAt != null && reservation.ExpiresAt <= now)
            .OrderBy(reservation => reservation.ExpiresAt)
            .Take(batchSize)
            .ToListAsync(cancellationToken);

        foreach (var reservation in due.Where(reservation => reservation.Expire(now)))
        {
            await booking.ReleaseAsync(reservation.VisitSessionId, reservation.TotalQuantity, cancellationToken);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return due.Count;
        }
        catch (DbUpdateConcurrencyException)
        {
            logger.LogInformation("Conflicto de concurrencia al expirar reservas; se reintentará en el siguiente ciclo.");
            db.ChangeTracker.Clear();
            return 0;
        }
    }

    private async Task PublishConfirmedAsync(Reservation reservation, CancellationToken cancellationToken)
    {
        foreach (var handler in eventHandlers)
        {
            await handler.OnConfirmedAsync(reservation, cancellationToken);
        }
    }

    private Task<Reservation?> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        db.Reservations
            .Include(reservation => reservation.Items)
            .Include(reservation => reservation.Payment)
            .FirstOrDefaultAsync(reservation => reservation.Id == id, cancellationToken);

    private async Task<Result> SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            return Error.Conflict("reservation.concurrency", "La reserva cambió mientras se procesaba la operación. Actualiza e inténtalo de nuevo.");
        }
    }

    private bool CanAccess(Guid ownerId) => currentUser.IsAdministrator || currentUser.UserId == ownerId;

    private static Error NotFound() => Error.NotFound("reservation.not_found", "La reserva no existe.");
}
