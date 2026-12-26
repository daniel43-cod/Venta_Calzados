using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Application.Comun;
using Zapateria.Domain.Catalogo;
using Zapateria.Domain.Common;

namespace Zapateria.Application.Catalogo.Basicos;

/// <summary>
/// Tallas EU y US. El sistema no cambia después de creada (las variantes la usan tal como viene en la caja);
/// valor y orden sí. Se listan por sistema (EU primero) y por orden.
/// </summary>
public sealed class GestionTallas(IZapateriaDbContext db) : IGestionCatalogo<ConsultaTallas, SolicitudTalla, TallaResumen>
{
    public async Task<Pagina<TallaResumen>> ListarAsync(ConsultaTallas consulta, CancellationToken cancellationToken)
    {
        var tallas = db.Tallas.AsNoTracking();
        if (consulta.Activo is { } activo)
        {
            tallas = tallas.Where(t => t.Activo == activo);
        }

        if (consulta.Sistema is { } sistema)
        {
            tallas = tallas.Where(t => t.Sistema == sistema);
        }

        if (Paginacion.NormalizarBusqueda(consulta.Busqueda) is { } texto)
        {
            var valor = texto.ToUpperInvariant();
            tallas = tallas.Where(t => t.Valor.Contains(valor));
        }

        var pagina = await tallas
            .OrderBy(t => t.Sistema).ThenBy(t => t.Orden).ThenBy(t => t.Id)
            .Select(t => new { t.Id, t.Sistema, t.Valor, t.Orden, t.Activo })
            .PaginarAsync(consulta, cancellationToken);
        return pagina.Mapear(t => new TallaResumen(t.Id, t.Sistema, t.Valor, Talla.EtiquetaDe(t.Sistema, t.Valor), t.Orden, t.Activo));
    }

    public async Task<Resultado<TallaResumen>> CrearAsync(SolicitudTalla solicitud, CancellationToken cancellationToken)
    {
        if (await RepetidaAsync(solicitud.Sistema, solicitud.Valor, exceptoId: null, cancellationToken))
        {
            return ErroresCatalogoBasico.TallaRepetida;
        }

        var talla = new Talla(solicitud.Sistema, solicitud.Valor, solicitud.Orden);
        db.Tallas.Add(talla);
        await db.SaveChangesAsync(cancellationToken);
        return Resumen(talla);
    }

    /// <summary>El sistema de la solicitud se ignora al editar: una talla EU no pasa a ser US.</summary>
    public async Task<Resultado<TallaResumen>> ActualizarAsync(long id, SolicitudTalla solicitud, CancellationToken cancellationToken)
    {
        var talla = await db.Tallas.SingleOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (talla is null)
        {
            return ErroresCatalogoBasico.TallaNoEncontrada;
        }

        if (await RepetidaAsync(talla.Sistema, solicitud.Valor, id, cancellationToken))
        {
            return ErroresCatalogoBasico.TallaRepetida;
        }

        talla.Actualizar(solicitud.Valor, solicitud.Orden);
        await db.SaveChangesAsync(cancellationToken);
        return Resumen(talla);
    }

    public async Task<Resultado<TallaResumen>> CambiarEstadoAsync(long id, bool activo, CancellationToken cancellationToken)
    {
        var talla = await db.Tallas.SingleOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (talla is null)
        {
            return ErroresCatalogoBasico.TallaNoEncontrada;
        }

        if (activo)
        {
            talla.Activar();
        }
        else
        {
            talla.Desactivar();
        }

        await db.SaveChangesAsync(cancellationToken);
        return Resumen(talla);
    }

    private Task<bool> RepetidaAsync(SistemaTalla sistema, string valor, long? exceptoId, CancellationToken cancellationToken)
    {
        var normalizado = Talla.NormalizarValor(valor);
        return db.Tallas.AnyAsync(t => t.Sistema == sistema && t.Valor == normalizado && t.Id != exceptoId, cancellationToken);
    }

    private static TallaResumen Resumen(Talla t) => new(t.Id, t.Sistema, t.Valor, t.Etiqueta, t.Orden, t.Activo);
}
