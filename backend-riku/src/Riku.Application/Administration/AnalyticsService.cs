using Microsoft.EntityFrameworkCore;
using Riku.Application.Abstractions;
using Riku.Domain.Catalog;
using Riku.Domain.Common;
using Riku.Domain.Identity;
using Riku.Domain.Reservations;
using Riku.Domain.Scheduling;

namespace Riku.Application.Administration;

public sealed record AnalyticsPeriodDto(int Days, DateOnly From, DateOnly To, DateOnly PreviousFrom, DateOnly PreviousTo);
public sealed record AnalyticsMetricDto(decimal Current, decimal Previous, decimal? ChangePercentage, string Format = "number");
public sealed record AnalyticsPointDto(string Label, decimal Value, decimal? SecondaryValue = null);
public sealed record AnalyticsChartDto(string Key, string Title, string Kind, IReadOnlyList<AnalyticsPointDto> Points);
public sealed record AnalyticsResponseDto(
    string Scope,
    AnalyticsPeriodDto Period,
    IReadOnlyDictionary<string, AnalyticsMetricDto> Metrics,
    IReadOnlyList<AnalyticsChartDto> Charts);
public sealed record DashboardModuleDto(string Scope, string Title, string Path, AnalyticsMetricDto Primary, AnalyticsMetricDto Secondary);
public sealed record DashboardAnalyticsDto(AnalyticsPeriodDto Period, IReadOnlyList<DashboardModuleDto> Modules, IReadOnlyList<AnalyticsChartDto> Charts);

/// <summary>Agregaciones administrativas de solo lectura. Todas las consultas se ejecutan en SQL Server.</summary>
public sealed class AnalyticsService(IRikuDbContext db, IClock clock)
{
    private static readonly int[] AllowedDays = [7, 30, 90];

    public async Task<Result<DashboardAnalyticsDto>> GetDashboardAsync(int days, CancellationToken cancellationToken)
    {
        var periodResult = CreatePeriod(days);
        if (periodResult.IsFailure) return periodResult.Error!;
        var period = periodResult.Value;
        var bounds = CreateBounds(period);

        var reservations = await CompareCountAsync(db.Reservations.AsNoTracking().Select(x => x.CreatedAt), bounds, cancellationToken);
        var revenue = await CompareReservationSumAsync(bounds, cancellationToken);
        var sessions = await CompareDateCountAsync(db.VisitSessions.AsNoTracking().Select(x => x.VisitDate), period, cancellationToken);
        var priceChanges = await CompareDateCountAsync(db.TicketPrices.AsNoTracking().Select(x => x.ValidFrom), period, cancellationToken);
        var users = await CompareCountAsync(
            from user in db.Users.AsNoTracking()
            join role in db.UserRoles.AsNoTracking() on user.Id equals role.UserId
            where role.RoleId == RoleNames.VisitorId
            select user.CreatedAt,
            bounds,
            cancellationToken);
        var museumReservations = await CompareMuseumReservationsAsync(bounds, cancellationToken);
        var reservationTrend = await db.Reservations.AsNoTracking()
            .Where(x => x.CreatedAt >= bounds.CurrentFrom && x.CreatedAt < bounds.CurrentTo)
            .GroupBy(x => x.CreatedAt.Date)
            .OrderBy(x => x.Key)
            .Select(x => new AnalyticsPointDto(
                x.Key.ToString("dd/MM"),
                x.Count(),
                x.Where(y => y.Status == ReservationStatus.Confirmed).Sum(y => y.TotalAmount)))
            .ToListAsync(cancellationToken);
        var reservationStatus = await db.Reservations.AsNoTracking()
            .Where(x => x.CreatedAt >= bounds.CurrentFrom && x.CreatedAt < bounds.CurrentTo)
            .GroupBy(x => x.Status)
            .Select(x => new AnalyticsPointDto(x.Key.ToString(), x.Count()))
            .ToListAsync(cancellationToken);

        return new DashboardAnalyticsDto(period, [
            new("museums", "Museos", "/admin/museos", museumReservations, Metric(await db.Museums.CountAsync(x => x.IsActive, cancellationToken), 0)),
            new("sessions", "Horarios", "/admin/sesiones", sessions, Metric(await db.VisitSessions.Where(x => x.VisitDate >= period.From && x.VisitDate <= period.To).SumAsync(x => (int?)x.ReservedCapacity, cancellationToken) ?? 0, 0)),
            new("prices", "Tarifas", "/admin/tarifas", priceChanges, Metric(await db.TicketTypes.CountAsync(x => x.IsActive, cancellationToken), 0)),
            new("reservations", "Reservas", "/admin/reservas", reservations, revenue with { Format = "currency" }),
            new("users", "Usuarios", "/admin/usuarios", users, Metric(await db.Users.CountAsync(x => x.IsActive, cancellationToken), 0))
        ], [
            new("reservationTrend", "Actividad e ingresos de reservas", "line", reservationTrend),
            new("reservationStatus", "Estado de las reservas", "doughnut", reservationStatus)
        ]);
    }

    public async Task<Result<AnalyticsResponseDto>> GetMuseumsAsync(int days, CancellationToken cancellationToken)
    {
        var context = CreateContext(days);
        if (context.IsFailure) return context.Error!;
        var (period, bounds) = context.Value;

        var reservations = await CompareMuseumReservationsAsync(bounds, cancellationToken);
        var tickets = await CompareTicketQuantityAsync(bounds, cancellationToken);
        var revenue = await CompareReservationSumAsync(bounds, cancellationToken);
        var occupancy = await CompareOccupancyAsync(period, cancellationToken);
        var ranking = await (
            from reservation in db.Reservations.AsNoTracking()
            join session in db.VisitSessions.AsNoTracking() on reservation.VisitSessionId equals session.Id
            join museum in db.Museums.AsNoTracking() on session.MuseumId equals museum.Id
            where reservation.CreatedAt >= bounds.CurrentFrom && reservation.CreatedAt < bounds.CurrentTo
            group reservation by museum.Name into grouped
            orderby grouped.Count() descending
            select new AnalyticsPointDto(grouped.Key, grouped.Count(), grouped.Sum(x => x.TotalAmount)))
            .Take(10).ToListAsync(cancellationToken);
        var types = await db.Museums.AsNoTracking().Where(x => x.IsActive)
            .GroupBy(x => x.MuseumType)
            .Select(x => new AnalyticsPointDto(x.Key == MuseumType.National ? "Nacional" : "Privado", x.Count()))
            .ToListAsync(cancellationToken);

        return Response("museums", period,
            new Dictionary<string, AnalyticsMetricDto>
            {
                ["activeMuseums"] = Metric(await db.Museums.CountAsync(x => x.IsActive, cancellationToken), 0),
                ["reservations"] = reservations,
                ["ticketsSold"] = tickets,
                ["revenue"] = revenue with { Format = "currency" },
                ["occupancy"] = occupancy with { Format = "percent" }
            },
            [new("ranking", "Reservas e ingresos por museo", "bar", ranking), new("types", "Museos por tipo", "doughnut", types)]);
    }

    public async Task<Result<AnalyticsResponseDto>> GetSessionsAsync(int days, CancellationToken cancellationToken)
    {
        var context = CreateContext(days);
        if (context.IsFailure) return context.Error!;
        var (period, _) = context.Value;
        var sessions = db.VisitSessions.AsNoTracking();
        var current = sessions.Where(x => x.VisitDate >= period.From && x.VisitDate <= period.To);
        var previous = sessions.Where(x => x.VisitDate >= period.PreviousFrom && x.VisitDate <= period.PreviousTo);
        var trend = await current.GroupBy(x => x.VisitDate).OrderBy(x => x.Key)
            .Select(x => new AnalyticsPointDto(x.Key.ToString("dd/MM"), x.Count(), x.Sum(y => y.ReservedCapacity)))
            .ToListAsync(cancellationToken);
        var statuses = await current.GroupBy(x => x.Status)
            .Select(x => new AnalyticsPointDto(x.Key.ToString(), x.Count())).ToListAsync(cancellationToken);

        return Response("sessions", period,
            new Dictionary<string, AnalyticsMetricDto>
            {
                ["scheduled"] = Metric(await current.CountAsync(cancellationToken), await previous.CountAsync(cancellationToken)),
                ["capacity"] = Metric(await current.SumAsync(x => (int?)x.Capacity, cancellationToken) ?? 0, await previous.SumAsync(x => (int?)x.Capacity, cancellationToken) ?? 0),
                ["reserved"] = Metric(await current.SumAsync(x => (int?)x.ReservedCapacity, cancellationToken) ?? 0, await previous.SumAsync(x => (int?)x.ReservedCapacity, cancellationToken) ?? 0),
                ["occupancy"] = Metric(await AverageOccupancyAsync(current, cancellationToken), await AverageOccupancyAsync(previous, cancellationToken), "percent")
            }, [new("trend", "Sesiones y cupos reservados por día", "line", trend), new("statuses", "Sesiones por estado", "doughnut", statuses)]);
    }

    public async Task<Result<AnalyticsResponseDto>> GetPricesAsync(int days, CancellationToken cancellationToken)
    {
        var context = CreateContext(days);
        if (context.IsFailure) return context.Error!;
        var (period, _) = context.Value;
        var currentPrices = db.TicketPrices.AsNoTracking().Where(x => x.IsActive && x.ValidFrom <= period.To && (x.ValidTo == null || x.ValidTo >= period.To));
        var previousPrices = db.TicketPrices.AsNoTracking().Where(x => x.IsActive && x.ValidFrom <= period.PreviousTo && (x.ValidTo == null || x.ValidTo >= period.PreviousTo));
        var priceChanges = await CompareDateCountAsync(db.TicketPrices.AsNoTracking().Select(x => x.ValidFrom), period, cancellationToken);
        var byMuseum = await (
            from price in currentPrices
            join type in db.TicketTypes.AsNoTracking() on price.TicketTypeId equals type.Id
            join museum in db.Museums.AsNoTracking() on type.MuseumId equals museum.Id
            group price by museum.Name into grouped
            orderby grouped.Average(x => x.Amount) descending
            select new AnalyticsPointDto(grouped.Key, grouped.Average(x => x.Amount)))
            .Take(10).ToListAsync(cancellationToken);
        var ranges = await currentPrices.GroupBy(x => x.Amount == 0 ? "Gratis" : x.Amount <= 15 ? "S/ 0.01–15" : x.Amount <= 30 ? "S/ 15.01–30" : "Más de S/ 30")
            .Select(x => new AnalyticsPointDto(x.Key, x.Count())).ToListAsync(cancellationToken);

        return Response("prices", period,
            new Dictionary<string, AnalyticsMetricDto>
            {
                ["activeTypes"] = Metric(await db.TicketTypes.CountAsync(x => x.IsActive, cancellationToken), 0),
                ["freePrices"] = Metric(await currentPrices.CountAsync(x => x.Amount == 0, cancellationToken), await previousPrices.CountAsync(x => x.Amount == 0, cancellationToken)),
                ["averagePrice"] = Metric(await currentPrices.AverageAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0, await previousPrices.AverageAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0, "currency"),
                ["priceChanges"] = priceChanges
            }, [new("museumAverage", "Precio promedio vigente por museo", "bar", byMuseum), new("ranges", "Tarifas por rango", "doughnut", ranges)]);
    }

    public async Task<Result<AnalyticsResponseDto>> GetReservationsAsync(int days, CancellationToken cancellationToken)
    {
        var context = CreateContext(days);
        if (context.IsFailure) return context.Error!;
        var (period, bounds) = context.Value;
        var current = db.Reservations.AsNoTracking().Where(x => x.CreatedAt >= bounds.CurrentFrom && x.CreatedAt < bounds.CurrentTo);
        var previous = db.Reservations.AsNoTracking().Where(x => x.CreatedAt >= bounds.PreviousFrom && x.CreatedAt < bounds.PreviousTo);
        var dailyRows = await current.GroupBy(x => x.CreatedAt.Date).OrderBy(x => x.Key)
            .Select(x => new { x.Key, Count = x.Count(), Revenue = x.Where(y => y.Status == ReservationStatus.Confirmed).Sum(y => y.TotalAmount) })
            .ToListAsync(cancellationToken);
        var statuses = await current.GroupBy(x => x.Status).Select(x => new AnalyticsPointDto(x.Key.ToString(), x.Count())).ToListAsync(cancellationToken);
        var ticketTypes = await (
            from reservation in current
            join item in db.ReservationItems.AsNoTracking() on reservation.Id equals item.ReservationId
            join type in db.TicketTypes.AsNoTracking() on item.TicketTypeId equals type.Id
            group item by type.Name into grouped
            orderby grouped.Sum(x => x.Quantity) descending
            select new AnalyticsPointDto(grouped.Key, grouped.Sum(x => x.Quantity)))
            .ToListAsync(cancellationToken);
        var currentTotal = await current.CountAsync(cancellationToken);
        var previousTotal = await previous.CountAsync(cancellationToken);
        var currentConfirmed = await current.CountAsync(x => x.Status == ReservationStatus.Confirmed, cancellationToken);
        var previousConfirmed = await previous.CountAsync(x => x.Status == ReservationStatus.Confirmed, cancellationToken);

        return Response("reservations", period,
            new Dictionary<string, AnalyticsMetricDto>
            {
                ["total"] = Metric(currentTotal, previousTotal),
                ["confirmed"] = Metric(currentConfirmed, previousConfirmed),
                ["confirmationRate"] = Metric(Rate(currentConfirmed, currentTotal), Rate(previousConfirmed, previousTotal), "percent"),
                ["revenue"] = (await CompareReservationSumAsync(bounds, cancellationToken)) with { Format = "currency" }
            }, [new("daily", "Reservas e ingresos por día", "line", dailyRows.Select(x => new AnalyticsPointDto(x.Key.ToString("dd/MM"), x.Count, x.Revenue)).ToList()), new("statuses", "Reservas por estado", "doughnut", statuses), new("ticketTypes", "Entradas vendidas por tipo", "bar", ticketTypes)]);
    }

    public async Task<Result<AnalyticsResponseDto>> GetUsersAsync(int days, CancellationToken cancellationToken)
    {
        var context = CreateContext(days);
        if (context.IsFailure) return context.Error!;
        var (period, bounds) = context.Value;
        var visitors = from user in db.Users.AsNoTracking()
                       join role in db.UserRoles.AsNoTracking() on user.Id equals role.UserId
                       where role.RoleId == RoleNames.VisitorId
                       select user;
        var newVisitors = await CompareCountAsync(visitors.Select(x => x.CreatedAt), bounds, cancellationToken);
        var activeNow = await visitors.CountAsync(x => x.IsActive, cancellationToken);
        var withReservations = await visitors.CountAsync(x => db.Reservations.Any(r => r.UserId == x.Id), cancellationToken);
        var registrations = await visitors.Where(x => x.CreatedAt >= bounds.CurrentFrom && x.CreatedAt < bounds.CurrentTo)
            .GroupBy(x => x.CreatedAt.Date).OrderBy(x => x.Key)
            .Select(x => new AnalyticsPointDto(x.Key.ToString("dd/MM"), x.Count())).ToListAsync(cancellationToken);
        var roles = await (from role in db.Roles.AsNoTracking()
                           join userRole in db.UserRoles.AsNoTracking() on role.Id equals userRole.RoleId
                           group userRole by role.Name into grouped
                           select new AnalyticsPointDto(grouped.Key, grouped.Count())).ToListAsync(cancellationToken);
        var states = await db.Users.AsNoTracking().GroupBy(x => x.IsActive)
            .Select(x => new AnalyticsPointDto(x.Key ? "Activos" : "Inactivos", x.Count())).ToListAsync(cancellationToken);

        return Response("users", period,
            new Dictionary<string, AnalyticsMetricDto>
            {
                ["visitors"] = Metric(await visitors.CountAsync(cancellationToken), 0),
                ["newVisitors"] = newVisitors,
                ["activeAccounts"] = Metric(activeNow, 0),
                ["withReservations"] = Metric(withReservations, 0)
            }, [new("registrations", "Nuevos registros por día", "line", registrations), new("roles", "Usuarios por rol", "doughnut", roles), new("states", "Usuarios por estado", "doughnut", states)]);
    }

    public static decimal? CalculateChange(decimal current, decimal previous) =>
        previous == 0 ? current == 0 ? 0 : null : Math.Round((current - previous) / previous * 100m, 2);

    private Result<AnalyticsPeriodDto> CreatePeriod(int days)
    {
        if (!AllowedDays.Contains(days)) return Error.Validation("analytics.invalid_period", "El periodo debe ser de 7, 30 o 90 días.");
        var to = clock.LocalToday;
        var from = to.AddDays(-(days - 1));
        var previousTo = from.AddDays(-1);
        return new AnalyticsPeriodDto(days, from, to, previousTo.AddDays(-(days - 1)), previousTo);
    }

    private Result<(AnalyticsPeriodDto Period, PeriodBounds Bounds)> CreateContext(int days)
    {
        var period = CreatePeriod(days);
        return period.IsFailure ? period.Error! : (period.Value, CreateBounds(period.Value));
    }

    private PeriodBounds CreateBounds(AnalyticsPeriodDto period) => new(
        ToUtc(period.From), ToUtc(period.To.AddDays(1)), ToUtc(period.PreviousFrom), ToUtc(period.PreviousTo.AddDays(1)));

    private DateTime ToUtc(DateOnly localDate) => clock.UtcNow - (clock.LocalNow - localDate.ToDateTime(TimeOnly.MinValue));

    private static AnalyticsResponseDto Response(string scope, AnalyticsPeriodDto period, IReadOnlyDictionary<string, AnalyticsMetricDto> metrics, IReadOnlyList<AnalyticsChartDto> charts) => new(scope, period, metrics, charts);
    private static AnalyticsMetricDto Metric(decimal current, decimal previous, string format = "number") => new(current, previous, CalculateChange(current, previous), format);
    private static decimal Rate(decimal numerator, decimal denominator) => denominator == 0 ? 0 : Math.Round(numerator / denominator * 100m, 2);

    private async Task<AnalyticsMetricDto> CompareCountAsync(IQueryable<DateTime> dates, PeriodBounds bounds, CancellationToken ct) => Metric(
        await dates.CountAsync(x => x >= bounds.CurrentFrom && x < bounds.CurrentTo, ct),
        await dates.CountAsync(x => x >= bounds.PreviousFrom && x < bounds.PreviousTo, ct));

    private static async Task<AnalyticsMetricDto> CompareDateCountAsync(IQueryable<DateOnly> dates, AnalyticsPeriodDto period, CancellationToken ct) => Metric(
        await dates.CountAsync(x => x >= period.From && x <= period.To, ct),
        await dates.CountAsync(x => x >= period.PreviousFrom && x <= period.PreviousTo, ct));

    private async Task<AnalyticsMetricDto> CompareReservationSumAsync(PeriodBounds bounds, CancellationToken ct) => Metric(
        await db.Reservations.Where(x => x.Status == ReservationStatus.Confirmed && x.CreatedAt >= bounds.CurrentFrom && x.CreatedAt < bounds.CurrentTo).SumAsync(x => (decimal?)x.TotalAmount, ct) ?? 0,
        await db.Reservations.Where(x => x.Status == ReservationStatus.Confirmed && x.CreatedAt >= bounds.PreviousFrom && x.CreatedAt < bounds.PreviousTo).SumAsync(x => (decimal?)x.TotalAmount, ct) ?? 0);

    private Task<AnalyticsMetricDto> CompareMuseumReservationsAsync(PeriodBounds bounds, CancellationToken ct) => CompareCountAsync(db.Reservations.AsNoTracking().Select(x => x.CreatedAt), bounds, ct);

    private async Task<AnalyticsMetricDto> CompareTicketQuantityAsync(PeriodBounds bounds, CancellationToken ct)
    {
        var items = from item in db.ReservationItems.AsNoTracking() join reservation in db.Reservations.AsNoTracking() on item.ReservationId equals reservation.Id where reservation.Status == ReservationStatus.Confirmed select new { item.Quantity, reservation.CreatedAt };
        return Metric(
            await items.Where(x => x.CreatedAt >= bounds.CurrentFrom && x.CreatedAt < bounds.CurrentTo).SumAsync(x => (int?)x.Quantity, ct) ?? 0,
            await items.Where(x => x.CreatedAt >= bounds.PreviousFrom && x.CreatedAt < bounds.PreviousTo).SumAsync(x => (int?)x.Quantity, ct) ?? 0);
    }

    private async Task<AnalyticsMetricDto> CompareOccupancyAsync(AnalyticsPeriodDto period, CancellationToken ct) => Metric(
        await AverageOccupancyAsync(db.VisitSessions.AsNoTracking().Where(x => x.VisitDate >= period.From && x.VisitDate <= period.To), ct),
        await AverageOccupancyAsync(db.VisitSessions.AsNoTracking().Where(x => x.VisitDate >= period.PreviousFrom && x.VisitDate <= period.PreviousTo), ct), "percent");

    private static async Task<decimal> AverageOccupancyAsync(IQueryable<VisitSession> query, CancellationToken ct)
    {
        var sums = await query.GroupBy(_ => 1).Select(x => new { Capacity = x.Sum(y => y.Capacity), Reserved = x.Sum(y => y.ReservedCapacity) }).SingleOrDefaultAsync(ct);
        return sums is null ? 0 : Rate(sums.Reserved, sums.Capacity);
    }

    private sealed record PeriodBounds(DateTime CurrentFrom, DateTime CurrentTo, DateTime PreviousFrom, DateTime PreviousTo);
}
