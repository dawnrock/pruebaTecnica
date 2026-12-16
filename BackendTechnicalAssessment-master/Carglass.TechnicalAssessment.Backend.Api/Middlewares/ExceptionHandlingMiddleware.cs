using Carglass.TechnicalAssessment.Backend.BL.Exceptions;   // excepciones de negocio
using Microsoft.AspNetCore.Mvc;                             // ProblemDetails

namespace Carglass.TechnicalAssessment.Backend.Api.Middlewares;

// Middleware: pieza por la que pasan TODAS las peticiones, antes y después del controller.
public class ExceptionHandlingMiddleware
{
    // Siguiente paso del pipeline (otros middlewares y, al final, el controller).
    private readonly RequestDelegate _next;
    // Logger para registrar los errores inesperados.
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    // ASP.NET inyecta ambos al crear el middleware.
    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    // Se ejecuta en cada petición.
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            // Deja pasar la petición al resto del pipeline (controller → AppService...).
            await _next(context);
        }
        catch (Exception ex)
        {
            // "switch expression": elige código HTTP y título según el TIPO de excepción.
            var (status, title) = ex switch
            {
                BusinessValidationException => (StatusCodes.Status400BadRequest, "Error de validación"),
                NotFoundException           => (StatusCodes.Status404NotFound, "Recurso no encontrado"),
                ConflictException           => (StatusCodes.Status409Conflict, "Conflicto"),
                _                           => (StatusCodes.Status500InternalServerError, "Error interno") // cualquier otra
            };

            // Solo los errores inesperados (500) van al log con todo el detalle.
            if (status == StatusCodes.Status500InternalServerError)
                _logger.LogError(ex, "Error no controlado");

            // ProblemDetails: formato estándar de errores HTTP (RFC 7807).
            var problem = new ProblemDetails
            {
                Status = status,
                Title = title,
                // En un 500 NUNCA se expone el detalle interno; en el resto, el mensaje de negocio.
                Detail = status == StatusCodes.Status500InternalServerError
                    ? "Se ha producido un error inesperado."
                    : ex.Message
            };

            // En validación se añade la lista de errores (campo "errors" del JSON).
            if (ex is BusinessValidationException validation)
                problem.Extensions["errors"] = validation.Errors;

            // Escribe la respuesta: código + JSON.
            context.Response.StatusCode = status;
            await context.Response.WriteAsJsonAsync(problem);
        }
    }
}
