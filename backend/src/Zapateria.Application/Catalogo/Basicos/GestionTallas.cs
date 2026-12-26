using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Application.Comun;
using Zapateria.Domain.Catalogo;
using Zapateria.Domain.Common;

namespace Zapateria.Application.Catalogo.Basicos;

/// <summary>
/// Tallas: un número entero cada una, listadas de menor a mayor. Cambiar el número no renombra los SKU ya creados
/// (se proponen al crear variantes). Desactivar una talla solo impide usarla en variantes nuevas.
/// </summary>
public sealed class GestionTallas(IZapateriaDbContext db) : IGestionCatalogo<ConsultaTallas, SolicitudTalla, TallaResumen>
{
    public Task<Pagina<TallaResumen>> ListarAsync(ConsultaTallas consulta, CancellationToken cancellationToken)
    {
        var tallas = db.Tallas.AsNoTracking();
        if (consulta.Activo is { } activo)
        {
            tallas = tallas.Where(t => t.Activo == activo);
        }

        if (int.TryParse(Paginacion.NormalizarBusqueda(consulta.Busqueda), NumberStyles.None, CultureInfo.InvariantCulture, out var numero))
        {
            tallas = tallas.Where(t => t.Numero == numero);
        }

        return tallas
            .OrderBy(t => t.Numero)
            .Select(t => new TallaResumen(t.Id, t.Numero, t.Activo))
            .PaginarAsync(consulta, cancellationToken);
    }

    public async Task<Resultado<TallaResumen>> CrearAsync(SolicitudTalla solicitud, CancellationToken cancellationToken)
    {
        if (await RepetidaAsync(solicitud.Numero, exceptoId: null, cancellationToken))
        {
            return ErroresCatalogoBasico.TallaRepetida;
        }

        var talla = new Talla(solicitud.Numero);
        db.Tallas.Add(talla);
        await db.SaveChangesAsync(cancellationToken);
        return Resumen(talla);
    }

    public async Task<Resultado<TallaResumen>> ActualizarAsync(long id, SolicitudTalla solicitud, CancellationToken cancellationToken)
    {
        var talla = await db.Tallas.SingleOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (talla is null)
        {
            return ErroresCatalogoBasico.TallaNoEncontrada;
        }

        if (await RepetidaAsync(solicitud.Numero, id, cancellationToken))
        {
            return ErroresCatalogoBasico.TallaRepetida;
        }

        talla.CambiarNumero(solicitud.Numero);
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

    private Task<bool> RepetidaAsync(int numero, long? exceptoId, CancellationToken cancellationToken) =>
        db.Tallas.AnyAsync(t => t.Numero == numero && t.Id != exceptoId, cancellationToken);

    private static TallaResumen Resumen(Talla t) => new(t.Id, t.Numero, t.Activo);
}
