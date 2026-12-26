using FluentValidation;
using Zapateria.Domain.Common;

namespace Zapateria.Application.Comun;

/// <summary>Reglas de validación que usan varios módulos.</summary>
public static class ReglasComunes
{
    /// <summary>Texto obligatorio, sin quedar en blanco, con un largo máximo.</summary>
    public static IRuleBuilderOptions<T, string> TextoObligatorio<T>(this IRuleBuilder<T, string> regla, string campo, int longitudMaxima) =>
        regla
            .NotEmpty().WithMessage($"Escribe {campo}.")
            .Must(texto => texto is null || texto.Trim().Length <= longitudMaxima)
            .WithMessage($"Máximo {longitudMaxima} caracteres.");

    /// <summary>Precio en quetzales: mayor que cero, con 2 decimales como máximo.</summary>
    public static IRuleBuilderOptions<T, decimal> PrecioValido<T>(this IRuleBuilder<T, decimal> regla) =>
        regla.Must(Dinero.EsPrecioValido).WithMessage("El precio debe ser mayor que cero, con 2 decimales como máximo.");
}
