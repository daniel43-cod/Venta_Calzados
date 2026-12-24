using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Zapateria.Application.Abstracciones;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Application.Usuarios;

public interface IInicializadorSeguridad
{
    Task EjecutarAsync(CancellationToken cancellationToken);
}

/// <summary>
/// Se ejecuta al iniciar la API:
/// 1. copia el catálogo de permisos del código a la tabla "permisos";
/// 2. da al rol Administrador los permisos que aparecen por primera vez;
/// 3. en la primera instalación, crea el superadministrador (desde la configuración) y los roles iniciales.
/// Todo se guarda en un solo SaveChanges: o se aplica completo o no se aplica nada.
/// </summary>
public sealed class InicializadorSeguridad(
    IZapateriaDbContext db,
    IHasherContrasenas hasher,
    IOptions<OpcionesSuperadmin> opciones,
    IValidator<OpcionesSuperadmin> validador,
    ILogger<InicializadorSeguridad> logger) : IInicializadorSeguridad
{
    /// <summary>El sistema actúa con nivel de superadmin solo al instalar, para asignar permisos a los roles iniciales.</summary>
    private static readonly ActorSeguridad Sistema = new(0, TipoRol.Superadmin, Permisos.Todos.ToHashSet());

    public async Task EjecutarAsync(CancellationToken cancellationToken)
    {
        var nuevos = await SincronizarPermisosAsync(cancellationToken);
        await DarPermisosNuevosAlAdministradorAsync(nuevos, cancellationToken);
        var superadminCreado = await CrearSuperadminSiFaltaAsync(cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        if (superadminCreado is not null)
        {
            // Solo el id: ningún dato personal ni de la cuenta en los logs.
            logger.LogInformation("Primera instalación: se creó el superadministrador (id {Id}) y los roles iniciales.", superadminCreado.Id);
        }
    }

    private async Task<IReadOnlyList<string>> SincronizarPermisosAsync(CancellationToken cancellationToken)
    {
        var existentes = await db.Permisos.ToDictionaryAsync(p => p.Codigo, cancellationToken);
        var nuevos = new List<string>();

        foreach (var definicion in Permisos.Catalogo)
        {
            if (existentes.Remove(definicion.Codigo, out var permiso))
            {
                permiso.Actualizar(definicion);
                continue;
            }

            db.Permisos.Add(new Permiso(definicion));
            nuevos.Add(definicion.Codigo);
        }

        foreach (var retirado in existentes.Values)
        {
            // Un permiso que se quitó del código ya no protege nada: se retira del catálogo y de los roles.
            logger.LogWarning("El permiso {Codigo} ya no existe en el código; se retira del catálogo y de los roles.", retirado.Codigo);
            db.Permisos.Remove(retirado);
        }

        return nuevos;
    }

    private async Task DarPermisosNuevosAlAdministradorAsync(IReadOnlyList<string> nuevos, CancellationToken cancellationToken)
    {
        if (nuevos.Count == 0)
        {
            return;
        }

        var administrador = await db.Roles
            .Include(r => r.Permisos)
            .SingleAsync(r => r.Tipo == TipoRol.Admin, cancellationToken);

        foreach (var codigo in nuevos)
        {
            administrador.AgregarPermisoNuevoDelCatalogo(codigo);
        }

        logger.LogInformation("Permisos nuevos en el catálogo: {Permisos}. Se asignaron al rol Administrador.", string.Join(", ", nuevos));
    }

    private async Task<Usuario?> CrearSuperadminSiFaltaAsync(CancellationToken cancellationToken)
    {
        var existe = await db.Usuarios.AnyAsync(u => u.Rol.Tipo == TipoRol.Superadmin, cancellationToken);
        if (existe)
        {
            return null;
        }

        var datos = opciones.Value;
        var validacion = await validador.ValidateAsync(datos, cancellationToken);
        if (!validacion.IsValid)
        {
            var errores = string.Join("; ", validacion.Errors.Select(e => $"{OpcionesSuperadmin.Seccion}:{e.PropertyName}: {e.ErrorMessage}"));
            throw new InvalidOperationException(
                $"No existe el superadministrador y su configuración no es válida ({errores}). " +
                "En desarrollo, configúrala con 'dotnet user-secrets' (ver README).");
        }

        var rolSuperadmin = await db.Roles.SingleAsync(r => r.Tipo == TipoRol.Superadmin, cancellationToken);
        var superadmin = Usuario.Crear(
            datos.Nombre, datos.Apellido, datos.Telefono, datos.Usuario, hasher.Calcular(datos.Contrasena), rolSuperadmin).Valor;
        db.Usuarios.Add(superadmin);

        await CrearRolesInicialesAsync(cancellationToken);
        return superadmin;
    }

    private async Task CrearRolesInicialesAsync(CancellationToken cancellationToken)
    {
        foreach (var (nombre, descripcion, permisos) in RolesIniciales.Todos)
        {
            var existe = await db.Roles.AnyAsync(r => r.Nombre == nombre, cancellationToken);
            if (existe)
            {
                continue;
            }

            var rol = Rol.CrearNormal(nombre, descripcion);
            var asignacion = rol.AsignarPermisos(permisos, Sistema);
            if (asignacion.EsFalla)
            {
                throw new InvalidOperationException($"El rol inicial {nombre} no es válido: {asignacion.Error.Mensaje}");
            }

            db.Roles.Add(rol);
        }
    }
}
