using FluentValidation;
using Zapateria.Application.Comun;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Application.Usuarios.Roles;

public sealed class ConsultaRolesValidator : ValidadorConsultaPaginada<ConsultaRoles>;

public sealed class SolicitudRolValidator : AbstractValidator<SolicitudRol>
{
    public SolicitudRolValidator()
    {
        RuleFor(s => s.Nombre)
            .Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("Es obligatorio.")
            .Must(v => v is null || v.Trim().Length <= Rol.NombreLongitudMaxima)
                .WithMessage($"Debe tener como máximo {Rol.NombreLongitudMaxima} caracteres.");
        RuleFor(s => s.Descripcion)
            .Must(v => v is null || v.Trim().Length <= Rol.DescripcionLongitudMaxima)
            .WithMessage($"Debe tener como máximo {Rol.DescripcionLongitudMaxima} caracteres.");
        RuleFor(s => s.Permisos).NotNull().WithMessage("Indica los permisos del rol (puede ser una lista vacía).");
    }
}
