using Riku.Domain.Ticketing;

namespace Riku.UnitTests.Ticketing;

public sealed class TicketTests
{
    private static readonly DateOnly Today = new(2026, 11, 18);
    private static readonly DateTime Now = new(2026, 11, 18, 15, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Admin = Guid.NewGuid();

    private static Ticket Issue() => Ticket.Issue(Guid.NewGuid(), "RK-ABCDEFGHJK", Now);

    [Fact]
    public void Valid_ticket_is_accepted_once_and_then_reported_as_used()
    {
        var ticket = Issue();

        var first = ticket.Validate(Today, Today, requireVisitDate: true, Admin, Now, "Puerta 1");
        var second = ticket.Validate(Today, Today, requireVisitDate: true, Admin, Now.AddMinutes(1), null);

        Assert.Equal(TicketScanResult.Accepted, first.Result);
        Assert.Equal(TicketScanResult.AlreadyUsed, second.Result);
        Assert.Equal(TicketStatus.Used, ticket.Status);
        Assert.Equal(Now, ticket.UsedAt);
        Assert.Equal(2, ticket.Scans.Count);
    }

    [Fact]
    public void Ticket_for_a_past_visit_expires()
    {
        var ticket = Issue();

        var scan = ticket.Validate(Today.AddDays(-1), Today, requireVisitDate: true, Admin, Now, null);

        Assert.Equal(TicketScanResult.Expired, scan.Result);
        Assert.Equal(TicketStatus.Expired, ticket.Status);
    }

    [Fact]
    public void Future_ticket_is_rejected_when_visit_date_is_required()
    {
        var ticket = Issue();

        var scan = ticket.Validate(Today.AddDays(2), Today, requireVisitDate: true, Admin, Now, null);

        Assert.Equal(TicketScanResult.NotForToday, scan.Result);
        Assert.Equal(TicketStatus.Valid, ticket.Status);
    }

    [Fact]
    public void Future_ticket_is_accepted_when_visit_date_is_not_required()
    {
        var ticket = Issue();

        var scan = ticket.Validate(Today.AddDays(2), Today, requireVisitDate: false, Admin, Now, null);

        Assert.Equal(TicketScanResult.Accepted, scan.Result);
    }

    [Fact]
    public void Cancelled_ticket_is_rejected_and_used_ticket_is_not_cancelled()
    {
        var cancelled = Issue();
        cancelled.Cancel();
        Assert.Equal(TicketScanResult.Cancelled, cancelled.Validate(Today, Today, true, Admin, Now, null).Result);

        var used = Issue();
        used.Validate(Today, Today, true, Admin, Now, null);
        used.Cancel();
        Assert.Equal(TicketStatus.Used, used.Status);
    }
}
