using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace Zapateria.Api.Comun;

/// <summary>
/// Errores de enlace: valores que ASP.NET no puede convertir antes de llegar a FluentValidation
/// (por ejemplo <c>genero=7</c> o <c>marcaId=abc</c>). Responden como el resto: 400 con ValidationProblemDetails,
/// mensajes en español y campos en camelCase, para que el front los ubique igual.
/// </summary>
internal static class ErroresDeEnlace
{
    private const string ValorNoValido = "El valor no es válido.";

    public static void MensajesEnEspanol(DefaultModelBindingMessageProvider mensajes)
    {
        mensajes.SetAttemptedValueIsInvalidAccessor((valor, _) => $"El valor «{valor}» no es válido.");
        mensajes.SetNonPropertyAttemptedValueIsInvalidAccessor(valor => $"El valor «{valor}» no es válido.");
        mensajes.SetUnknownValueIsInvalidAccessor(_ => ValorNoValido);
        mensajes.SetNonPropertyUnknownValueIsInvalidAccessor(() => ValorNoValido);
        mensajes.SetValueIsInvalidAccessor(valor => $"El valor «{valor}» no es válido.");
        mensajes.SetValueMustBeANumberAccessor(_ => "Escribe un número.");
        mensajes.SetNonPropertyValueMustBeANumberAccessor(() => "Escribe un número.");
        mensajes.SetValueMustNotBeNullAccessor(_ => "Este dato es obligatorio.");
        mensajes.SetMissingBindRequiredValueAccessor(_ => "Este dato es obligatorio.");
        mensajes.SetMissingKeyOrValueAccessor(() => "Este dato es obligatorio.");
        mensajes.SetMissingRequestBodyRequiredValueAccessor(() => "Falta el contenido de la petición.");
    }

    /// <summary>Misma forma que FiltroValidacion: los campos en camelCase en cada tramo.</summary>
    public static IActionResult Responder(ActionContext contexto)
    {
        var errores = new ModelStateDictionary();
        foreach (var (campo, entrada) in contexto.ModelState)
        {
            foreach (var error in entrada.Errors)
            {
                errores.AddModelError(FiltroValidacion.NombreCampo(campo), string.IsNullOrEmpty(error.ErrorMessage) ? ValorNoValido : error.ErrorMessage);
            }
        }

        var problema = contexto.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>()
            .CreateValidationProblemDetails(contexto.HttpContext, errores, StatusCodes.Status400BadRequest, "Datos no válidos");
        return new BadRequestObjectResult(problema);
    }
}
