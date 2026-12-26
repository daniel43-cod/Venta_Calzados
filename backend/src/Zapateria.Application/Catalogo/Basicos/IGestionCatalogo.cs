using Zapateria.Application.Comun;
using Zapateria.Domain.Common;

namespace Zapateria.Application.Catalogo.Basicos;

/// <summary>Operaciones comunes de las listas del catálogo (marcas, categorías, colores y tallas).</summary>
public interface IGestionCatalogo<in TConsulta, in TSolicitud, TResumen>
{
    Task<Pagina<TResumen>> ListarAsync(TConsulta consulta, CancellationToken cancellationToken);

    Task<Resultado<TResumen>> CrearAsync(TSolicitud solicitud, CancellationToken cancellationToken);

    Task<Resultado<TResumen>> ActualizarAsync(long id, TSolicitud solicitud, CancellationToken cancellationToken);

    Task<Resultado<TResumen>> CambiarEstadoAsync(long id, bool activo, CancellationToken cancellationToken);
}
