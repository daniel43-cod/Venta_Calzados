using Zapateria.Application.Comun;

namespace Zapateria.Application.Compras.Proveedores;

/// <summary>Proveedores: búsqueda por parte del nombre, del NIT o del teléfono, y estado.</summary>
public sealed record ConsultaProveedores(
    int Pagina = 1,
    int TamanoPagina = Paginacion.TamanoPorDefecto,
    string? Busqueda = null,
    bool? Activo = null) : IConsultaPaginada;

/// <summary>Crear o editar. Solo el nombre es obligatorio; el NIT puede llevar guiones o espacios.</summary>
public sealed record SolicitudProveedor(string Nombre, string? Nit, string? Telefono, string? Correo, string? Direccion);

public sealed record ProveedorResumen(
    long Id, string Nombre, string? Nit, string? Telefono, string? Correo, string? Direccion, bool Activo) : IConId;
