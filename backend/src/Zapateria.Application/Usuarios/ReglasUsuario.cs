using FluentValidation;
using Zapateria.Domain.Common;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Application.Usuarios;

/// <summary>
/// Reglas de formato de los datos de un usuario, escritas una sola vez y usadas por todos los validadores
/// (crear, editar, restablecer contraseña y la configuración del superadmin inicial).
/// El nombre de usuario se valida ya normalizado (sin espacios a los lados y en minúsculas).
/// </summary>
public static class ReglasUsuario
{
    public static IRuleBuilderOptions<T, string> NombrePersona<T>(this IRuleBuilder<T, string> regla, int longitudMaxima) =>
        regla
            .Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("Es obligatorio.")
            .Must(v => v is null || v.Trim().Length <= longitudMaxima).WithMessage($"Debe tener como máximo {longitudMaxima} caracteres.");

    public static IRuleBuilderOptions<T, string> TelefonoValido<T>(this IRuleBuilder<T, string> regla) =>
        regla
            .Must(Telefono.EsValido)
            .WithMessage($"Debe tener exactamente {Telefono.Longitud} dígitos, solo números.");

    public static IRuleBuilderOptions<T, string> NombreUsuarioValido<T>(this IRuleBuilder<T, string> regla) =>
        regla
            .Must(Domain.Common.NombreUsuario.EsValido)
            .WithMessage($"Debe tener de {Domain.Common.NombreUsuario.LongitudMinima} a {Domain.Common.NombreUsuario.LongitudMaxima} caracteres: " +
                "letras sin tildes, números, punto o guion bajo, sin espacios.");

    public static IRuleBuilderOptions<T, string> ContrasenaValida<T>(this IRuleBuilder<T, string> regla) =>
        regla
            .NotEmpty().WithMessage("Es obligatoria.")
            .MinimumLength(Usuario.ContrasenaLongitudMinima)
                .WithMessage($"Debe tener al menos {Usuario.ContrasenaLongitudMinima} caracteres.")
            .MaximumLength(Usuario.ContrasenaLongitudMaxima)
                .WithMessage($"Debe tener como máximo {Usuario.ContrasenaLongitudMaxima} caracteres.");
}
