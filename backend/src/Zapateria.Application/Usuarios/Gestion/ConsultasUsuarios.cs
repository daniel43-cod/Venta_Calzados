using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Application.Usuarios.Autenticacion;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Application.Usuarios.Gestion;

/// <summary>Consultas compartidas por los casos de uso de usuarios: qué usuarios ve el actor y cómo se proyectan.</summary>
internal static class ConsultasUsuarios
{
    /// <summary>Uno mismo y los usuarios de nivel inferior (<see cref="PoliticaJerarquia.PuedeVerUsuario"/>, traducido a SQL).</summary>
    public static IQueryable<Usuario> VisiblesPara(this IQueryable<Usuario> usuarios, ActorSeguridad actor)
    {
        var tiposInferiores = TiposInferiores(actor.Tipo);
        return usuarios.Where(u => u.Id == actor.UsuarioId || tiposInferiores.Contains(u.Rol.Tipo));
    }

    /// <summary>Niveles por debajo del actor. Se compara con una lista porque el tipo se guarda como texto.</summary>
    public static List<TipoRol> TiposInferiores(TipoRol tipo) => Enum.GetValues<TipoRol>().Where(t => t < tipo).ToList();

    public static IQueryable<UsuarioResumen> ComoResumen(this IQueryable<Usuario> usuarios, ActorSeguridad actor) =>
        usuarios.Select(u => new UsuarioResumen(
            u.Id,
            u.Nombre,
            u.Apellido,
            u.Telefono,
            u.NombreUsuario,
            new RolDeUsuario(u.Rol.Id, u.Rol.Nombre, u.Rol.Tipo),
            u.Activo,
            u.Id != actor.UsuarioId));

    public static Task<UsuarioResumen> ResumenAsync(
        this IZapateriaDbContext db, long usuarioId, ActorSeguridad actor, CancellationToken cancellationToken) =>
        db.Usuarios.AsNoTracking().Where(u => u.Id == usuarioId).ComoResumen(actor).SingleAsync(cancellationToken);

    /// <summary>El usuario a modificar, con su rol, solo si el actor puede verlo; si no, como si no existiera.</summary>
    public static Task<Usuario?> BuscarVisibleAsync(
        this IZapateriaDbContext db, long usuarioId, ActorSeguridad actor, CancellationToken cancellationToken) =>
        db.Usuarios.Include(u => u.Rol).VisiblesPara(actor).SingleOrDefaultAsync(u => u.Id == usuarioId, cancellationToken);
}
