using FluentValidation;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Application.Usuarios.Autenticacion;

/// <summary>
/// Al iniciar sesión solo se exige que haya algo escrito y que no sea enorme.
/// El formato no se valida aquí: cualquier dato que no coincida responde "usuario o contraseña incorrectos".
/// </summary>
public sealed class SolicitudInicioSesionValidator : AbstractValidator<SolicitudInicioSesion>
{
    public SolicitudInicioSesionValidator()
    {
        RuleFor(s => s.NombreUsuario)
            .NotEmpty().WithMessage("Escribe tu nombre de usuario.")
            .MaximumLength(Domain.Common.NombreUsuario.LongitudMaxima + 20).WithMessage("El nombre de usuario es demasiado largo.");
        RuleFor(s => s.Contrasena)
            .NotEmpty().WithMessage("Escribe tu contraseña.")
            .MaximumLength(Usuario.ContrasenaLongitudMaxima).WithMessage("La contraseña es demasiado larga.");
    }
}

public sealed class SolicitudCambioContrasenaValidator : AbstractValidator<SolicitudCambioContrasena>
{
    public SolicitudCambioContrasenaValidator()
    {
        RuleFor(s => s.ContrasenaActual)
            .NotEmpty().WithMessage("Escribe tu contraseña actual.")
            .MaximumLength(Usuario.ContrasenaLongitudMaxima).WithMessage("La contraseña es demasiado larga.");
        RuleFor(s => s.ContrasenaNueva).ContrasenaValida();
    }
}
