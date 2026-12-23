using Zapateria.Application.Comun;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Application.Usuarios.Roles;

public sealed record ConsultaRoles(
    int Pagina = 1,
    int TamanoPagina = Paginacion.TamanoPorDefecto,
    string? Busqueda = null,
    bool? Activo = null) : IConsultaPaginada;

public sealed record RolResumen(
    long Id,
    string Nombre,
    string? Descripcion,
    TipoRol Tipo,
    bool Activo,
    int UsuariosActivos,
    IReadOnlyList<string> Permisos);

/// <summary>Crear o editar un rol. En el rol Administrador (solo el superadmin lo ve) nombre y descripción no cambian.</summary>
public sealed record SolicitudRol(string Nombre, string? Descripcion, IReadOnlyList<string> Permisos);

public sealed record PermisoDelCatalogo(string Codigo, string Descripcion);

/// <summary>Permisos de un módulo, como los muestra el panel al asignarlos a un rol.</summary>
public sealed record ModuloDePermisos(string Modulo, IReadOnlyList<PermisoDelCatalogo> Permisos);
