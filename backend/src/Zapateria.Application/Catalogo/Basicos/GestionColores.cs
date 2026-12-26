using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Application.Comun;
using Zapateria.Domain.Catalogo;
using Zapateria.Domain.Common;

namespace Zapateria.Application.Catalogo.Basicos;

/// <summary>
/// Colores. Cambiar la abreviatura no renombra los SKU ya creados (se proponen al crear variantes).
/// Desactivar un color no toca las variantes que ya lo usan; solo impide usarlo en variantes nuevas.
/// </summary>
public sealed class GestionColores(IZapateriaDbContext db) : IGestionCatalogo<ConsultaCatalogo, SolicitudColor, ColorResumen>
{
    public Task<Pagina<ColorResumen>> ListarAsync(ConsultaCatalogo consulta, CancellationToken cancellationToken)
    {
        var colores = db.Colores.AsNoTracking();
        if (consulta.Activo is { } activo)
        {
            colores = colores.Where(c => c.Activo == activo);
        }

        if (Paginacion.NormalizarBusqueda(consulta.Busqueda) is { } texto)
        {
            var abreviatura = texto.ToUpperInvariant();
            colores = colores.Where(c => c.Nombre.Contains(texto) || c.Abreviatura.Contains(abreviatura));
        }

        return colores
            .OrderBy(c => c.Nombre).ThenBy(c => c.Id)
            .Select(c => new ColorResumen(c.Id, c.Nombre, c.Abreviatura, c.Hex, c.Activo))
            .PaginarAsync(consulta, cancellationToken);
    }

    public async Task<Resultado<ColorResumen>> CrearAsync(SolicitudColor solicitud, CancellationToken cancellationToken)
    {
        if (await EnUsoAsync(solicitud, exceptoId: null, cancellationToken) is { } enUso)
        {
            return enUso;
        }

        var color = new Color(solicitud.Nombre, solicitud.Abreviatura, solicitud.Hex);
        db.Colores.Add(color);
        await db.SaveChangesAsync(cancellationToken);
        return Resumen(color);
    }

    public async Task<Resultado<ColorResumen>> ActualizarAsync(long id, SolicitudColor solicitud, CancellationToken cancellationToken)
    {
        var color = await db.Colores.SingleOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (color is null)
        {
            return ErroresCatalogoBasico.ColorNoEncontrado;
        }

        if (await EnUsoAsync(solicitud, id, cancellationToken) is { } enUso)
        {
            return enUso;
        }

        color.Actualizar(solicitud.Nombre, solicitud.Abreviatura, solicitud.Hex);
        await db.SaveChangesAsync(cancellationToken);
        return Resumen(color);
    }

    public async Task<Resultado<ColorResumen>> CambiarEstadoAsync(long id, bool activo, CancellationToken cancellationToken)
    {
        var color = await db.Colores.SingleOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (color is null)
        {
            return ErroresCatalogoBasico.ColorNoEncontrado;
        }

        if (activo)
        {
            color.Activar();
        }
        else
        {
            color.Desactivar();
        }

        await db.SaveChangesAsync(cancellationToken);
        return Resumen(color);
    }

    private async Task<Error?> EnUsoAsync(SolicitudColor solicitud, long? exceptoId, CancellationToken cancellationToken)
    {
        var nombre = solicitud.Nombre.Trim();
        if (await db.Colores.AnyAsync(c => c.Nombre == nombre && c.Id != exceptoId, cancellationToken))
        {
            return ErroresCatalogoBasico.ColorRepetido;
        }

        var abreviatura = Color.NormalizarAbreviatura(solicitud.Abreviatura);
        return await db.Colores.AnyAsync(c => c.Abreviatura == abreviatura && c.Id != exceptoId, cancellationToken)
            ? ErroresCatalogoBasico.AbreviaturaRepetida
            : null;
    }

    private static ColorResumen Resumen(Color c) => new(c.Id, c.Nombre, c.Abreviatura, c.Hex, c.Activo);
}
