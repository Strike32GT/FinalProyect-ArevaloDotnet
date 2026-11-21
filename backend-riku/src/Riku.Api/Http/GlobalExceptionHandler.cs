using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Riku.Api.Http;

/// <summary>
/// Convierte fallas inesperadas en <see cref="ProblemDetails"/> sin exponer detalles internos.
/// Las violaciones de unicidad que superan las validaciones previas se informan como conflicto.
/// </summary>
public sealed class GlobalExceptionHandler(IProblemDetailsService problemDetails, ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title, detail) = exception switch
        {
            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "Conflicto", "El recurso cambió mientras se procesaba la operación. Actualiza e inténtalo de nuevo."),
            DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 } } => (StatusCodes.Status409Conflict, "Conflicto", "Ya existe un registro con los mismos datos únicos."),
            DbUpdateException { InnerException: SqlException { Number: 547 } } => (StatusCodes.Status409Conflict, "Conflicto", "La operación viola una regla de integridad de los datos."),
            BadHttpRequestException badRequest => (badRequest.StatusCode, "Solicitud inválida", badRequest.Message),
            OperationCanceledException when httpContext.RequestAborted.IsCancellationRequested => (499, "Solicitud cancelada", "El cliente canceló la solicitud."),
            _ => (StatusCodes.Status500InternalServerError, "Error interno", "Ocurrió un error inesperado. Inténtalo nuevamente más tarde.")
        };

        if (status >= 500)
        {
            logger.LogError(exception, "Error no controlado en {Method} {Path}.", httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            logger.LogWarning(exception, "Solicitud rechazada en {Method} {Path}: {Detail}", httpContext.Request.Method, httpContext.Request.Path, detail);
        }

        httpContext.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails { Status = status, Title = title, Detail = detail }
        });
    }
}
