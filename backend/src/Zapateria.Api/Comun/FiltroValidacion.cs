using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Zapateria.Api.Comun;

/// <summary>
/// Valida en el servidor cada argumento que tenga un validador de FluentValidation, antes de llegar al controlador.
/// Si hay errores responde 400 con ValidationProblemDetails (un mensaje por campo).
/// </summary>
internal sealed class FiltroValidacion(IServiceProvider servicios) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var errores = new ModelStateDictionary();
        foreach (var argumento in context.ActionArguments.Values.OfType<object>())
        {
            await ValidarAsync(argumento, errores, context.HttpContext.RequestAborted);
        }

        if (!errores.IsValid)
        {
            var problema = context.HttpContext.RequestServices.GetRequiredService<Microsoft.AspNetCore.Mvc.Infrastructure.ProblemDetailsFactory>()
                .CreateValidationProblemDetails(context.HttpContext, errores, StatusCodes.Status400BadRequest, "Datos no válidos");
            context.Result = new BadRequestObjectResult(problema);
            return;
        }

        await next();
    }

    private async Task ValidarAsync(object argumento, ModelStateDictionary errores, CancellationToken cancellationToken)
    {
        var tipoValidador = typeof(IValidator<>).MakeGenericType(argumento.GetType());
        if (servicios.GetService(tipoValidador) is not IValidator validador)
        {
            return;
        }

        var resultado = await validador.ValidateAsync(new ValidationContext<object>(argumento), cancellationToken);
        foreach (var error in resultado.Errors)
        {
            errores.AddModelError(NombreCampo(error.PropertyName), error.ErrorMessage);
        }
    }

    /// <summary>
    /// Los campos se nombran como en el JSON (camelCase), así el front los ubica.
    /// En listas cada tramo va en camelCase: <c>Tallas[0].ExistenciaMinima</c> → <c>tallas[0].existenciaMinima</c>.
    /// </summary>
    internal static string NombreCampo(string propiedad) =>
        string.Join('.', propiedad.Split('.').Select(PrimeraEnMinuscula));

    private static string PrimeraEnMinuscula(string tramo) =>
        string.IsNullOrEmpty(tramo) ? tramo : char.ToLowerInvariant(tramo[0]) + tramo[1..];
}
