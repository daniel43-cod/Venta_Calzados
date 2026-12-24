using Microsoft.AspNetCore.Mvc;
using Zapateria.Domain.Common;

namespace Zapateria.Api.Comun;

/// <summary>Traduce los errores de negocio a respuestas ProblemDetails (RFC 9457) con el código HTTP que corresponde.</summary>
public static class RespuestasHttp
{
    public const string ExtensionCodigo = "codigo";

    public static ObjectResult Problema(this ControllerBase controlador, Error error)
    {
        var estado = EstadoHttp(error.Tipo);
        var problema = controlador.ProblemDetailsFactory.CreateProblemDetails(
            controlador.HttpContext, statusCode: estado, title: Titulo(error.Tipo), detail: error.Mensaje);
        problema.Extensions[ExtensionCodigo] = error.Codigo;
        return new ObjectResult(problema) { StatusCode = estado };
    }

    private static int EstadoHttp(TipoError tipo) => tipo switch
    {
        TipoError.Validacion => StatusCodes.Status400BadRequest,
        TipoError.NoAutorizado => StatusCodes.Status401Unauthorized,
        TipoError.Prohibido => StatusCodes.Status403Forbidden,
        TipoError.NoEncontrado => StatusCodes.Status404NotFound,
        TipoError.Conflicto => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status500InternalServerError,
    };

    private static string Titulo(TipoError tipo) => tipo switch
    {
        TipoError.Validacion => "Datos no válidos",
        TipoError.NoAutorizado => "No autorizado",
        TipoError.Prohibido => "Acción no permitida",
        TipoError.NoEncontrado => "No encontrado",
        TipoError.Conflicto => "Conflicto",
        _ => "Error",
    };
}
