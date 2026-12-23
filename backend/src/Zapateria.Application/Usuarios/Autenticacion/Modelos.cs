using Zapateria.Application.Abstracciones;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Application.Usuarios.Autenticacion;

public sealed record SolicitudInicioSesion(string NombreUsuario, string Contrasena);

public sealed record SolicitudCambioContrasena(string ContrasenaActual, string ContrasenaNueva);

public sealed record RolDeUsuario(long Id, string Nombre, TipoRol Tipo);

/// <summary>Lo que el panel necesita saber del usuario con sesión: sus datos y sus permisos efectivos.</summary>
public sealed record PerfilUsuario(
    long Id,
    string Nombre,
    string Apellido,
    string Telefono,
    string NombreUsuario,
    RolDeUsuario Rol,
    IReadOnlyList<string> Permisos)
{
    /// <summary>Requiere el usuario con su rol y los permisos del rol cargados.</summary>
    public static PerfilUsuario Desde(Usuario usuario) => new(
        usuario.Id,
        usuario.Nombre,
        usuario.Apellido,
        usuario.Telefono,
        usuario.NombreUsuario,
        new RolDeUsuario(usuario.Rol.Id, usuario.Rol.Nombre, usuario.Rol.Tipo),
        usuario.Rol.PermisosEfectivos().Order(StringComparer.Ordinal).ToList());
}

/// <summary>
/// Resultado de iniciar o renovar sesión. El token de renovación viaja aparte (en una cookie HttpOnly):
/// la API nunca lo devuelve en el cuerpo de la respuesta.
/// </summary>
public sealed record SesionIniciada(TokenAcceso Acceso, string TokenRefresco, DateTime RefrescoExpiraEn, PerfilUsuario Perfil);
