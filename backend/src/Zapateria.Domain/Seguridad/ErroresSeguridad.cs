using Zapateria.Domain.Common;

namespace Zapateria.Domain.Seguridad;

/// <summary>Errores de negocio del módulo de seguridad. El código es estable: el front puede depender de él.</summary>
public static class ErroresSeguridad
{
    public static readonly Error RolDeSistemaNoEditable = Error.Prohibido(
        "rol.de_sistema",
        "Los roles Superadministrador y Administrador son de sistema: no se renombran, desactivan ni borran.");

    public static readonly Error RolConUsuariosActivos = Error.Conflicto(
        "rol.con_usuarios_activos",
        "No se puede desactivar un rol que tiene usuarios activos.");

    public static readonly Error RolInactivo = Error.Conflicto(
        "rol.inactivo",
        "No se puede asignar un rol inactivo.");

    public static readonly Error PermisosDeSuperadminInmutables = Error.Prohibido(
        "rol.superadmin_inmutable",
        "El rol Superadministrador siempre tiene todos los permisos.");

    public static readonly Error SoloSuperadminCambiaPermisosDeAdmin = Error.Prohibido(
        "rol.admin_solo_superadmin",
        "Solo el superadministrador puede cambiar los permisos del rol Administrador.");

    public static readonly Error RolFueraDeAlcance = Error.Prohibido(
        "rol.fuera_de_alcance",
        "No puedes gestionar un rol de tu mismo nivel o superior.");

    public static readonly Error PermisoExclusivoDeAdministracion = Error.Validacion(
        "rol.permiso_exclusivo_admin",
        "Los permisos para gestionar usuarios y roles solo pueden estar en el rol Administrador.");

    public static readonly Error PermisoNoPropio = Error.Prohibido(
        "rol.permiso_no_propio",
        "No puedes dar ni quitar permisos que tú no tienes.");

    public static Error PermisoInexistente(string codigo) => Error.Validacion(
        "rol.permiso_inexistente",
        $"El permiso '{codigo}' no existe en el catálogo.");

    public static readonly Error UsuarioFueraDeAlcance = Error.Prohibido(
        "usuario.fuera_de_alcance",
        "No puedes gestionar a un usuario de tu mismo nivel o superior.");

    public static readonly Error AccionSobreSiMismo = Error.Prohibido(
        "usuario.accion_sobre_si_mismo",
        "No puedes desactivarte, cambiarte el rol o el nombre de usuario, ni restablecer tu contraseña desde aquí; tu contraseña se cambia en Mi cuenta.");

    public static readonly Error RolNoAsignable = Error.Prohibido(
        "usuario.rol_no_asignable",
        "No puedes asignar un rol de tu mismo nivel o superior.");
}
