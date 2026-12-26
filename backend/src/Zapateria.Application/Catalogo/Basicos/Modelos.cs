using Zapateria.Application.Comun;
using Zapateria.Domain.Catalogo;

namespace Zapateria.Application.Catalogo.Basicos;

/// <summary>Consulta de marcas, categorías y colores: página, búsqueda por nombre y estado.</summary>
public sealed record ConsultaCatalogo(
    int Pagina = 1,
    int TamanoPagina = Paginacion.TamanoPorDefecto,
    string? Busqueda = null,
    bool? Activo = null) : IConsultaPaginada;

/// <summary>Consulta de tallas; además se pueden filtrar por sistema (EU o US).</summary>
public sealed record ConsultaTallas(
    int Pagina = 1,
    int TamanoPagina = Paginacion.TamanoMaximo,
    string? Busqueda = null,
    bool? Activo = null,
    SistemaTalla? Sistema = null) : IConsultaPaginada;

/// <summary>Una marca o una categoría.</summary>
public sealed record ElementoCatalogo(long Id, string Nombre, bool Activo) : IConId;

public sealed record ColorResumen(long Id, string Nombre, string Abreviatura, string? Hex, bool Activo) : IConId;

/// <summary>Una talla. <see cref="Etiqueta"/> es como se muestra: "40" en EU y "US 7.5" en US.</summary>
public sealed record TallaResumen(long Id, SistemaTalla Sistema, string Valor, string Etiqueta, int Orden, bool Activo) : IConId;

public sealed record SolicitudNombre(string Nombre);

public sealed record SolicitudColor(string Nombre, string Abreviatura, string? Hex);

public sealed record SolicitudTalla(SistemaTalla Sistema, string Valor, int Orden);
