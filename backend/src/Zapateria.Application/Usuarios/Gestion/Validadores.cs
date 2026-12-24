using FluentValidation;
using Zapateria.Application.Comun;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Application.Usuarios.Gestion;

public sealed class ConsultaUsuariosValidator : ValidadorConsultaPaginada<ConsultaUsuarios>;

public sealed class SolicitudCrearUsuarioValidator : AbstractValidator<SolicitudCrearUsuario>
{
    public SolicitudCrearUsuarioValidator()
    {
        RuleFor(s => s.Nombre).NombrePersona(Usuario.NombreLongitudMaxima);
        RuleFor(s => s.Apellido).NombrePersona(Usuario.ApellidoLongitudMaxima);
        RuleFor(s => s.Telefono).TelefonoValido();
        RuleFor(s => s.NombreUsuario).NombreUsuarioValido();
        RuleFor(s => s.Contrasena).ContrasenaValida();
        RuleFor(s => s.RolId).GreaterThan(0).WithMessage("Elige un rol.");
    }
}

public sealed class SolicitudActualizarUsuarioValidator : AbstractValidator<SolicitudActualizarUsuario>
{
    public SolicitudActualizarUsuarioValidator()
    {
        RuleFor(s => s.Nombre).NombrePersona(Usuario.NombreLongitudMaxima);
        RuleFor(s => s.Apellido).NombrePersona(Usuario.ApellidoLongitudMaxima);
        RuleFor(s => s.Telefono).TelefonoValido();
        RuleFor(s => s.NombreUsuario).NombreUsuarioValido();
        RuleFor(s => s.RolId).GreaterThan(0).WithMessage("Elige un rol.");
    }
}

public sealed class SolicitudRestablecerContrasenaValidator : AbstractValidator<SolicitudRestablecerContrasena>
{
    public SolicitudRestablecerContrasenaValidator()
    {
        RuleFor(s => s.ContrasenaNueva).ContrasenaValida();
    }
}
