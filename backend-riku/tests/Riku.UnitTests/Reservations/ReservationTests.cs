using Riku.Domain.Reservations;

namespace Riku.UnitTests.Reservations;

public sealed class ReservationTests
{
    private static readonly DateTime Now = new(2026, 11, 18, 15, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Adult = Guid.NewGuid();
    private static readonly Guid Child = Guid.NewGuid();

    private static Reservation Create(params ReservationLine[] lines) =>
        Reservation.Create(Guid.NewGuid(), Guid.NewGuid(), "RIKU-TEST0001", lines, "PEN", Now, TimeSpan.FromMinutes(30)).Value;

    [Fact]
    public void Paid_reservation_starts_pending_with_expiration_and_frozen_prices()
    {
        var reservation = Create(new ReservationLine(Adult, 2, 30m), new ReservationLine(Child, 1, 15m));

        Assert.Equal(ReservationStatus.Pending, reservation.Status);
        Assert.Equal(75m, reservation.TotalAmount);
        Assert.Equal(3, reservation.TotalQuantity);
        Assert.Equal(Now.AddMinutes(30), reservation.ExpiresAt);
    }

    [Fact]
    public void Free_reservation_is_confirmed_immediately_without_payment()
    {
        var reservation = Create(new ReservationLine(Adult, 2, 0m));

        Assert.Equal(ReservationStatus.Confirmed, reservation.Status);
        Assert.Null(reservation.ExpiresAt);
        Assert.Null(reservation.Payment);
        Assert.Equal(Now, reservation.ConfirmedAt);
    }

    [Fact]
    public void Duplicated_ticket_types_are_merged_into_one_item()
    {
        var reservation = Create(new ReservationLine(Adult, 1, 30m), new ReservationLine(Adult, 2, 30m));

        var item = Assert.Single(reservation.Items);
        Assert.Equal(3, item.Quantity);
        Assert.Equal(90m, item.Subtotal);
    }

    [Fact]
    public void More_than_the_maximum_tickets_is_rejected()
    {
        var result = Reservation.Create(Guid.NewGuid(), Guid.NewGuid(), "RIKU-X", [new ReservationLine(Adult, Reservation.MaxTicketsPerReservation + 1, 10m)], "PEN", Now, TimeSpan.FromMinutes(15));

        Assert.Equal("reservation.too_many_tickets", result.Error!.Code);
    }

    [Fact]
    public void Approved_payment_confirms_the_reservation()
    {
        var reservation = Create(new ReservationLine(Adult, 1, 30m));

        var payment = reservation.RegisterPayment(PaymentMethods.Stripe, approved: true, "STRIPE-1", Now.AddMinutes(1));

        Assert.Equal(PaymentStatus.Approved, payment.Value.Status);
        Assert.Equal(30m, payment.Value.Amount);
        Assert.Equal(ReservationStatus.Confirmed, reservation.Status);
        Assert.Null(reservation.ExpiresAt);
    }

    [Fact]
    public void Rejected_payment_can_be_retried_on_the_same_payment_row()
    {
        var reservation = Create(new ReservationLine(Adult, 1, 30m));

        var rejected = reservation.RegisterPayment(PaymentMethods.Yape, approved: false, "YAPE-1", Now.AddMinutes(1));
        Assert.Equal(PaymentStatus.Rejected, rejected.Value.Status);
        Assert.Equal(ReservationStatus.Pending, reservation.Status);

        var approved = reservation.RegisterPayment(PaymentMethods.Yape, approved: true, "SIM-2", Now.AddMinutes(2));

        Assert.Same(rejected.Value, approved.Value);
        Assert.Equal("SIM-2", approved.Value.Reference);
        Assert.Equal(ReservationStatus.Confirmed, reservation.Status);
    }

    [Fact]
    public void Expired_reservation_cannot_be_paid()
    {
        var reservation = Create(new ReservationLine(Adult, 1, 30m));

        var result = reservation.RegisterPayment(PaymentMethods.Stripe, approved: true, "STRIPE-1", Now.AddMinutes(31));

        Assert.Equal("reservation.expired", result.Error!.Code);
    }

    [Fact]
    public void Expire_only_affects_due_pending_reservations()
    {
        var reservation = Create(new ReservationLine(Adult, 1, 30m));

        Assert.False(reservation.Expire(Now.AddMinutes(5)));
        Assert.True(reservation.Expire(Now.AddMinutes(30)));
        Assert.Equal(ReservationStatus.Expired, reservation.Status);
    }

    [Fact]
    public void Cancelled_reservation_cannot_be_cancelled_again()
    {
        var reservation = Create(new ReservationLine(Adult, 1, 30m));
        reservation.Cancel(Now);

        var result = reservation.Cancel(Now);

        Assert.Equal("reservation.closed", result.Error!.Code);
        Assert.Equal(Now, reservation.CancelledAt);
    }
}
