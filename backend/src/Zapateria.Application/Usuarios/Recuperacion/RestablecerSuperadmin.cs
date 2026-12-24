using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Zapateria.Application.Abstracciones;
using Zapateria.Application.Usuarios.Autenticacion;
using Zapateria.Domain.Common;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Application.Usuarios.Recuperacion;

public sealed record SolicitudRestablecerSuperadmin(string ContrasenaNueva);

public sealed class SolicitudRestablecerSuperadminValidator : AbstractValidator<SolicitudRestablecerSuperadmin>
{
    public SolicitudRestablecerSuperadminValidator()
    {
        RuleFor(s => s.ContrasenaNueva).ContrasenaValida();
    }
}

public static class ErroresRecuperacion
{
    public static readonly Error SuperadminNoExiste = Error.NoEncontrado(
        "superadmin.no_existe",
        "No hay superadministrador. Arranca la API una vez para que se cree desde la configuración.");

    public static Error ContrasenaInvalida(string motivo) => Error.Validacion("superadmin.contrasena_invalida", motivo);
}

/// <summary>
/// Recuperación del superadministrador cuando olvidó su contraseña (nadie se la puede restablecer desde el panel).
/// Solo se usa desde el comando de servidor <c>restablecer-superadmin</c>. Asigna la contraseña nueva,
/// quita el bloqueo por intentos fallidos y cierra todas sus sesiones. En el registro queda solo su id.
/// </summary>
public sealed class RestablecerSuperadmin(
    IZapateriaDbContext db,
    IHasherContrasenas hasher,
    RevocadorSesiones revocador,
    IValidator<SolicitudRestablecerSuperadmin> validador,
    TimeProvider reloj,
    ILogger<RestablecerSuperadmin> logger)
{
    public async Task<Resultado<long>> EjecutarAsync(SolicitudRestablecerSuperadmin solicitud, CancellationToken cancellationToken)
    {
        var validacion = await validador.ValidateAsync(solicitud, cancellationToken);
        if (!validacion.IsValid)
        {
            return ErroresRecuperacion.ContrasenaInvalida(validacion.Errors[0].ErrorMessage);
        }

        var superadmin = await db.Usuarios.SingleOrDefaultAsync(u => u.Rol.Tipo == TipoRol.Superadmin, cancellationToken);
        if (superadmin is null)
        {
            return ErroresRecuperacion.SuperadminNoExiste;
        }

        superadmin.EstablecerPasswordHash(hasher.Calcular(solicitud.ContrasenaNueva));
        await revocador.RevocarAsync(superadmin.Id, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogWarning("Se restableció la contraseña del superadministrador (id {UsuarioId}) desde el comando de servidor.", superadmin.Id);
        return superadmin.Id;
    }
}
