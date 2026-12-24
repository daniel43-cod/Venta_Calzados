using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Domain.Common;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Application.Usuarios.Gestion;

/// <summary>Crea un usuario con un rol de nivel inferior al de quien lo crea (un admin no crea admins).</summary>
public sealed class CrearUsuario(
    IZapateriaDbContext db,
    IActorActual actorActual,
    IHasherContrasenas hasher,
    VerificadorUnicidad unicidad)
{
    public async Task<Resultado<UsuarioResumen>> EjecutarAsync(SolicitudCrearUsuario solicitud, CancellationToken cancellationToken)
    {
        var actor = await actorActual.ObtenerAsync(cancellationToken);
        var rol = await db.Roles.SingleOrDefaultAsync(r => r.Id == solicitud.RolId, cancellationToken);
        if (rol is null)
        {
            return ErroresUsuarios.RolInexistente;
        }

        var permitido = PoliticaJerarquia.PuedeAsignarRol(actor, rol);
        if (permitido.EsFalla)
        {
            return permitido.Error;
        }

        if (await unicidad.VerificarAsync(solicitud.NombreUsuario, solicitud.Telefono, exceptoId: null, cancellationToken) is { } enUso)
        {
            return enUso;
        }

        var creado = Usuario.Crear(
            solicitud.Nombre, solicitud.Apellido, solicitud.Telefono, solicitud.NombreUsuario, hasher.Calcular(solicitud.Contrasena), rol);
        if (creado.EsFalla)
        {
            return creado.Error;
        }

        db.Usuarios.Add(creado.Valor);
        await db.SaveChangesAsync(cancellationToken);
        return await db.ResumenAsync(creado.Valor.Id, actor, cancellationToken);
    }
}
