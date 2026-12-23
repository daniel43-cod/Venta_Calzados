using FluentValidation;

namespace Zapateria.Application.Usuarios;

/// <summary>
/// Datos del superadministrador inicial (sección "Superadmin" de la configuración).
/// En desarrollo van en user-secrets; en producción, en variables de entorno. Nunca en el repositorio.
/// Solo se usan si todavía no existe un superadministrador.
/// </summary>
public sealed class OpcionesSuperadmin
{
    public const string Seccion = "Superadmin";

    public string Nombre { get; init; } = string.Empty;
    public string Apellido { get; init; } = string.Empty;
    public string Telefono { get; init; } = string.Empty;
    public string Usuario { get; init; } = string.Empty;
    public string Contrasena { get; init; } = string.Empty;
}

public sealed class OpcionesSuperadminValidator : AbstractValidator<OpcionesSuperadmin>
{
    public OpcionesSuperadminValidator()
    {
        RuleFor(o => o.Nombre).NombrePersona(Domain.Seguridad.Usuario.NombreLongitudMaxima);
        RuleFor(o => o.Apellido).NombrePersona(Domain.Seguridad.Usuario.ApellidoLongitudMaxima);
        RuleFor(o => o.Telefono).TelefonoValido();
        RuleFor(o => o.Usuario).NombreUsuarioValido();
        RuleFor(o => o.Contrasena).ContrasenaValida();
    }
}
