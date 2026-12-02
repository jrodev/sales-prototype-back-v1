using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Sales.BuildingBlocks.Application.Tenancy;

namespace Sales.BuildingBlocks.Web.Errors;

/// <summary>Convierte las excepciones en respuestas ProblemDetails (RFC 7807).</summary>
public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        IResult result;

        switch (exception)
        {
            case ValidationException validation:
                var errors = validation.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());
                result = Results.ValidationProblem(errors, title: "Errores de validación");
                break;

            case TenantNotResolvedException:
                result = Results.Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Tenant no válido",
                    detail: exception.Message);
                break;

            default:
                logger.LogError(exception, "Error no controlado en {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
                result = Results.Problem(
                    statusCode: StatusCodes.Status500InternalServerError,
                    title: "Error interno del servidor",
                    detail: "Ocurrió un error inesperado. Use el identificador de correlación para el seguimiento.");
                break;
        }

        await result.ExecuteAsync(httpContext);
        return true;
    }
}
