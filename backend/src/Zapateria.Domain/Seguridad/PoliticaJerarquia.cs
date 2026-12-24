using Zapateria.Domain.Common;

namespace Zapateria.Domain.Seguridad;

/// <summary>
/// Reglas de quién puede gestionar a quién. Solo se gestiona a usuarios y roles de nivel inferior;
/// sobre sí mismo, cada quien solo edita sus datos (nombre, apellido y teléfono).
/// </summary>
public static class PoliticaJerarquia
{
    /// <summary>Usuarios que aparecen en la lista: los de nivel inferior y uno mismo.</summary>
    public static bool PuedeVerUsuario(ActorSeguridad actor, long usuarioId, TipoRol tipoUsuario) =>
        actor.UsuarioId == usuarioId || actor.Tipo > tipoUsuario;

    /// <summary>Roles que aparecen en la pestaña Roles: los de nivel inferior.</summary>
    public static bool PuedeVerRol(ActorSeguridad actor, TipoRol tipoRol) => actor.Tipo > tipoRol;

    public static Resultado PuedeEditarDatos(ActorSeguridad actor, long usuarioId, TipoRol tipoUsuario) =>
        PuedeVerUsuario(actor, usuarioId, tipoUsuario)
            ? Resultado.Exito()
            : ErroresSeguridad.UsuarioFueraDeAlcance;

    /// <summary>Activar, desactivar, cambiar el rol, cambiar el nombre de usuario o restablecer la contraseña: nunca sobre uno mismo.</summary>
    public static Resultado PuedeGestionar(ActorSeguridad actor, long usuarioId, TipoRol tipoUsuario)
    {
        if (actor.UsuarioId == usuarioId)
        {
            return ErroresSeguridad.AccionSobreSiMismo;
        }

        return actor.Tipo > tipoUsuario ? Resultado.Exito() : ErroresSeguridad.UsuarioFueraDeAlcance;
    }

    /// <summary>Solo se asignan roles de nivel inferior: nadie asigna el rol Superadministrador.</summary>
    public static Resultado PuedeAsignarRol(ActorSeguridad actor, Rol rol) =>
        actor.Tipo > rol.Tipo ? Resultado.Exito() : ErroresSeguridad.RolNoAsignable;
}
