using FluentValidation;
using Zapateria.Application.Comun;
using Zapateria.Domain.Common;
using Zapateria.Domain.Compras;

namespace Zapateria.Application.Compras.Proveedores;

public sealed class ConsultaProveedoresValidator : ValidadorConsultaPaginada<ConsultaProveedores>;

/// <summary>Lo opcional solo se valida si se escribió algo.</summary>
public sealed class SolicitudProveedorValidator : AbstractValidator<SolicitudProveedor>
{
    public SolicitudProveedorValidator()
    {
        RuleFor(s => s.Nombre).TextoObligatorio("el nombre", Proveedor.NombreLongitudMaxima);
        RuleFor(s => s.Nit)
            .Must(nit => Nit.EsValido(Nit.Normalizar(nit)))
            .When(s => !string.IsNullOrWhiteSpace(s.Nit))
            .WithMessage("El NIT no es válido: revisa los números y el dígito verificador (el último, que puede ser K).");
        RuleFor(s => s.Telefono)
            .Must(telefono => Telefono.EsValido(telefono?.Trim()))
            .When(s => !string.IsNullOrWhiteSpace(s.Telefono))
            .WithMessage($"El teléfono lleva exactamente {Telefono.Longitud} dígitos, solo números.");
        RuleFor(s => s.Correo)
            .Must(correo => correo!.Trim().Length <= Proveedor.CorreoLongitudMaxima)
            .WithMessage($"Máximo {Proveedor.CorreoLongitudMaxima} caracteres.")
            .Must(correo => CorreoValido(correo!.Trim()))
            .WithMessage("Escribe un correo válido, por ejemplo ventas@proveedor.com.")
            .When(s => !string.IsNullOrWhiteSpace(s.Correo));
        RuleFor(s => s.Direccion)
            .Must(direccion => direccion is null || direccion.Trim().Length <= Proveedor.DireccionLongitudMaxima)
            .WithMessage($"Máximo {Proveedor.DireccionLongitudMaxima} caracteres.");
    }

    /// <summary>Algo@algo.algo sin espacios: suficiente para atrapar errores de dedo (el correo no se usa para iniciar sesión).</summary>
    private static bool CorreoValido(string correo)
    {
        var arroba = correo.IndexOf('@');
        return arroba > 0
            && arroba == correo.LastIndexOf('@')
            && correo.IndexOf('.', arroba) > arroba + 1
            && !correo.EndsWith('.')
            && !correo.Any(char.IsWhiteSpace);
    }
}
