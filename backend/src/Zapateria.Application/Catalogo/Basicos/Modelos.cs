using Zapateria.Application.Comun;
using Zapateria.Domain.Catalogo;

namespace Zapateria.Application.Catalogo.Basicos;

/// <summary>Consulta de marcas, categorías y colores: página, búsqueda por nombre y estado.</summary>
public sealed record ConsultaCatalogo(
    int Pagina = 1,
    int TamanoPagina = Paginacion.TamanoPorDefecto,
    string? Busqueda = null,
    bool? Activo = null) : IConsultaPaginada;

/// <summary>Consulta de tallas. Son pocas: por defecto vienen todas en una página. La búsqueda es por número exacto.</summary>
public sealed record ConsultaTallas(
    int Pagina = 1,
    int TamanoPagina = Paginacion.TamanoMaximo,
    string? Busqueda = null,
    bool? Activo = null) : IConsultaPaginada;

/// <summary>Una marca o una categoría.</summary>
public sealed record ElementoCatalogo(long Id, string Nombre, bool Activo) : IConId;

public sealed record ColorResumen(long Id, string Nombre, string Abreviatura, string? Hex, bool Activo) : IConId;

public sealed record TallaResumen(long Id, int Numero, bool Activo) : IConId;

public sealed record SolicitudNombre(string Nombre);

public sealed record SolicitudColor(string Nombre, string Abreviatura, string? Hex);

public sealed record SolicitudTalla(int Numero);
