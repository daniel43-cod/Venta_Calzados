using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Application.Usuarios.Gestion;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Application.Usuarios.Roles;

internal static class ConsultasRoles
{
    /// <summary>Roles de nivel inferior al actor (<see cref="PoliticaJerarquia.PuedeVerRol"/>, traducido a SQL).</summary>
    public static IQueryable<Rol> VisiblesPara(this IQueryable<Rol> roles, ActorSeguridad actor)
    {
        var tiposInferiores = ConsultasUsuarios.TiposInferiores(actor.Tipo);
        return roles.Where(r => tiposInferiores.Contains(r.Tipo));
    }

    public static IQueryable<RolResumen> ComoResumen(this IQueryable<Rol> roles, IQueryable<Usuario> usuarios) =>
        roles.Select(r => new RolResumen(
            r.Id,
            r.Nombre,
            r.Descripcion,
            r.Tipo,
            r.Activo,
            usuarios.Count(u => u.RolId == r.Id && u.Activo),
            r.Permisos.Select(p => p.PermisoCodigo).OrderBy(c => c).ToList()));

    public static Task<RolResumen> ResumenAsync(this IZapateriaDbContext db, long rolId, CancellationToken cancellationToken) =>
        db.Roles.AsNoTracking().Where(r => r.Id == rolId).ComoResumen(db.Usuarios).SingleAsync(cancellationToken);

    public static Task<Rol?> BuscarVisibleAsync(
        this IZapateriaDbContext db, long rolId, ActorSeguridad actor, CancellationToken cancellationToken) =>
        db.Roles.Include(r => r.Permisos).VisiblesPara(actor).SingleOrDefaultAsync(r => r.Id == rolId, cancellationToken);

    /// <summary>El nombre es único sin distinguir mayúsculas (la columna es citext; aquí se compara igual para dar un mensaje claro).</summary>
    public static Task<bool> NombreEnUsoAsync(
        this IZapateriaDbContext db, string nombre, long? exceptoId, CancellationToken cancellationToken)
    {
        var buscado = nombre.Trim().ToLower();
        return db.Roles.AnyAsync(r => r.Nombre.ToLower() == buscado && r.Id != exceptoId, cancellationToken);
    }
}
