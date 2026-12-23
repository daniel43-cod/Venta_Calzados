using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Domain.Common;

namespace Zapateria.Application.Usuarios.Gestion;

/// <summary>
/// Revisa antes de guardar que nombre de usuario y teléfono no estén en uso, para responder un mensaje claro.
/// La base también los protege con índices únicos.
/// </summary>
public sealed class VerificadorUnicidad(IZapateriaDbContext db)
{
    public async Task<Error?> VerificarAsync(string nombreUsuario, string telefono, long? exceptoId, CancellationToken cancellationToken)
    {
        var normalizado = NombreUsuario.Normalizar(nombreUsuario);
        var telefonoLimpio = telefono.Trim();

        if (await db.Usuarios.AnyAsync(u => u.NombreUsuario == normalizado && u.Id != exceptoId, cancellationToken))
        {
            return ErroresUsuarios.NombreUsuarioEnUso;
        }

        return await db.Usuarios.AnyAsync(u => u.Telefono == telefonoLimpio && u.Id != exceptoId, cancellationToken)
            ? ErroresUsuarios.TelefonoEnUso
            : null;
    }
}
