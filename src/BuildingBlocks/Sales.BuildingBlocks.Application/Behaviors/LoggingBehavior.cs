using System.Diagnostics;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Sales.BuildingBlocks.Application.Behaviors;

/// <summary>Registra el inicio, el fin y la duración de cada comando o consulta.</summary>
public sealed class LoggingBehavior<TRequest, TResponse>(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var name = typeof(TRequest).Name;
        var started = Stopwatch.GetTimestamp();
        logger.LogInformation("Ejecutando {RequestName}", name);

        try
        {
            var response = await next();
            logger.LogInformation(
                "Completado {RequestName} en {ElapsedMs} ms",
                name,
                Stopwatch.GetElapsedTime(started).TotalMilliseconds);
            return response;
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "Falló {RequestName} tras {ElapsedMs} ms",
                name,
                Stopwatch.GetElapsedTime(started).TotalMilliseconds);
            throw;
        }
    }
}
