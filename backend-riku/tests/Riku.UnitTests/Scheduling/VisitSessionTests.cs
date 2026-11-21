using Riku.Domain.Common;
using Riku.Domain.Scheduling;

namespace Riku.UnitTests.Scheduling;

public sealed class VisitSessionTests
{
    private static readonly DateOnly VisitDate = new(2026, 12, 10);
    private static readonly DateTime BeforeVisit = new(2026, 12, 9, 12, 0, 0);

    private static VisitSession CreateSession(int capacity = 10) =>
        VisitSession.Create(Guid.NewGuid(), VisitDate, new TimeOnly(10, 0), new TimeOnly(12, 0), capacity).Value;

    [Fact]
    public void Reserve_within_capacity_increments_reserved_capacity()
    {
        var session = CreateSession(10);

        var result = session.Reserve(4, BeforeVisit);

        Assert.True(result.IsSuccess);
        Assert.Equal(4, session.ReservedCapacity);
        Assert.Equal(6, session.AvailableCapacity);
    }

    [Fact]
    public void Reserve_over_capacity_returns_conflict_and_keeps_state()
    {
        var session = CreateSession(3);
        session.Reserve(2, BeforeVisit);

        var result = session.Reserve(2, BeforeVisit);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
        Assert.Equal("session.insufficient_capacity", result.Error.Code);
        Assert.Equal(2, session.ReservedCapacity);
    }

    [Fact]
    public void Reserve_fails_when_session_already_started()
    {
        var session = CreateSession();

        var result = session.Reserve(1, VisitDate.ToDateTime(new TimeOnly(10, 5)));

        Assert.Equal("session.started", result.Error!.Code);
    }

    [Fact]
    public void Reserve_fails_when_session_is_closed()
    {
        var session = CreateSession();
        session.ChangeStatus(VisitSessionStatus.Closed);

        var result = session.Reserve(1, BeforeVisit);

        Assert.Equal("session.not_open", result.Error!.Code);
    }

    [Fact]
    public void Release_never_goes_below_zero()
    {
        var session = CreateSession();
        session.Reserve(2, BeforeVisit);

        session.Release(5);

        Assert.Equal(0, session.ReservedCapacity);
    }

    [Fact]
    public void Capacity_cannot_be_reduced_below_reserved_seats()
    {
        var session = CreateSession(10);
        session.Reserve(6, BeforeVisit);

        var result = session.Update(VisitDate, new TimeOnly(10, 0), new TimeOnly(12, 0), 5);

        Assert.Equal("session.capacity_below_reserved", result.Error!.Code);
        Assert.Equal(10, session.Capacity);
    }

    [Fact]
    public void Create_rejects_invalid_time_range()
    {
        var result = VisitSession.Create(Guid.NewGuid(), VisitDate, new TimeOnly(12, 0), new TimeOnly(10, 0), 10);

        Assert.Equal("session.invalid_time_range", result.Error!.Code);
    }

    [Fact]
    public void Cancelled_session_cannot_be_reopened()
    {
        var session = CreateSession();
        session.ChangeStatus(VisitSessionStatus.Cancelled);

        var result = session.ChangeStatus(VisitSessionStatus.Open);

        Assert.True(result.IsFailure);
        Assert.Equal(VisitSessionStatus.Cancelled, session.Status);
    }
}
