using Zapateria.Application.Comun;
using Zapateria.Application.Usuarios.Autenticacion;

namespace Zapateria.Application.Usuarios.Gestion;

public sealed record ConsultaUsuarios(
    int Pagina = 1,
    int TamanoPagina = Paginacion.TamanoPorDefecto,
    string? Busqueda = null,
    bool? Activo = null) : IConsultaPaginada;

/// <summary>Un usuario en la lista. <see cref="PuedeGestionar"/> es falso en la fila de uno mismo: solo puede editar sus datos.</summary>
public sealed record UsuarioResumen(
    long Id,
    string Nombre,
    string Apellido,
    string Telefono,
    string NombreUsuario,
    RolDeUsuario Rol,
    bool Activo,
    bool PuedeGestionar);

public sealed record SolicitudCrearUsuario(
    string Nombre,
    string Apellido,
    string Telefono,
    string NombreUsuario,
    string Contrasena,
    long RolId);

/// <summary>Edición de un usuario. Sobre uno mismo solo cambian nombre, apellido y teléfono.</summary>
public sealed record SolicitudActualizarUsuario(
    string Nombre,
    string Apellido,
    string Telefono,
    string NombreUsuario,
    long RolId);

public sealed record SolicitudEstado(bool Activo);

public sealed record SolicitudRestablecerContrasena(string ContrasenaNueva);

/// <summary>Rol que el usuario actual puede asignar (para el selector del formulario de usuario).</summary>
public sealed record RolAsignable(long Id, string Nombre);
