using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Riku.Application.Common;
using Riku.Application.Reservations;

namespace Riku.Infrastructure.BackgroundJobs;

/// <summary>Proceso interno del monolito que vence reservas pendientes y devuelve sus cupos.</summary>
public sealed class ReservationExpirationWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<ReservationOptions> options,
    ILogger<ReservationExpirationWorker> logger) : BackgroundService
{
    private const int BatchSize = 200;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.ExpirationWorkerEnabled)
        {
            logger.LogInformation("El proceso de expiración de reservas está deshabilitado.");
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(Math.Max(5, options.Value.ExpirationIntervalSeconds)));

        do
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var service = scope.ServiceProvider.GetRequiredService<ReservationService>();
                var expired = await service.ExpireDueAsync(BatchSize, stoppingToken);
                if (expired > 0)
                {
                    logger.LogInformation("Se vencieron {Count} reservas pendientes y se devolvieron sus cupos.", expired);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Error al vencer reservas pendientes.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
