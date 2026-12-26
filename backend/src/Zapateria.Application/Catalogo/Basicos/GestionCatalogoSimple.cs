using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Application.Comun;
using Zapateria.Domain.Catalogo;
using Zapateria.Domain.Common;

namespace Zapateria.Application.Catalogo.Basicos;

/// <summary>
/// Listar, crear, renombrar, activar y desactivar marcas o categorías: las dos tienen solo nombre y estado.
/// Desactivar no afecta a los productos que ya la tienen; solo impide elegirla en productos nuevos o al editar.
/// </summary>
public abstract class GestionCatalogoSimple<T>(IZapateriaDbContext db)
    : IGestionCatalogo<ConsultaCatalogo, SolicitudNombre, ElementoCatalogo>
    where T : CatalogoSimple
{
    protected IZapateriaDbContext Db { get; } = db;

    protected abstract DbSet<T> Conjunto { get; }
    protected abstract Error NoEncontrado { get; }
    protected abstract Error Repetido { get; }
    protected abstract T Nuevo(string nombre);

    public Task<Pagina<ElementoCatalogo>> ListarAsync(ConsultaCatalogo consulta, CancellationToken cancellationToken)
    {
        var elementos = Conjunto.AsNoTracking();
        if (consulta.Activo is { } activo)
        {
            elementos = elementos.Where(e => e.Activo == activo);
        }

        if (Paginacion.NormalizarBusqueda(consulta.Busqueda) is { } texto)
        {
            elementos = elementos.Where(e => e.Nombre.Contains(texto)); // citext: sin distinguir mayúsculas
        }

        return elementos
            .OrderBy(e => e.Nombre).ThenBy(e => e.Id)
            .Select(e => new ElementoCatalogo(e.Id, e.Nombre, e.Activo))
            .PaginarAsync(consulta, cancellationToken);
    }

    public async Task<Resultado<ElementoCatalogo>> CrearAsync(SolicitudNombre solicitud, CancellationToken cancellationToken)
    {
        if (await NombreEnUsoAsync(solicitud.Nombre, exceptoId: null, cancellationToken))
        {
            return Repetido;
        }

        var elemento = Nuevo(solicitud.Nombre);
        Conjunto.Add(elemento);
        await Db.SaveChangesAsync(cancellationToken);
        return Resumen(elemento);
    }

    public async Task<Resultado<ElementoCatalogo>> ActualizarAsync(long id, SolicitudNombre solicitud, CancellationToken cancellationToken)
    {
        var elemento = await Conjunto.SingleOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (elemento is null)
        {
            return NoEncontrado;
        }

        if (await NombreEnUsoAsync(solicitud.Nombre, id, cancellationToken))
        {
            return Repetido;
        }

        elemento.Renombrar(solicitud.Nombre);
        await Db.SaveChangesAsync(cancellationToken);
        return Resumen(elemento);
    }

    public async Task<Resultado<ElementoCatalogo>> CambiarEstadoAsync(long id, bool activo, CancellationToken cancellationToken)
    {
        var elemento = await Conjunto.SingleOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (elemento is null)
        {
            return NoEncontrado;
        }

        if (activo)
        {
            elemento.Activar();
        }
        else
        {
            elemento.Desactivar();
        }

        await Db.SaveChangesAsync(cancellationToken);
        return Resumen(elemento);
    }

    /// <summary>Revisa antes de guardar para responder un mensaje claro; la base también lo protege con un índice único.</summary>
    private Task<bool> NombreEnUsoAsync(string nombre, long? exceptoId, CancellationToken cancellationToken)
    {
        var limpio = nombre.Trim();
        return Conjunto.AnyAsync(e => e.Nombre == limpio && e.Id != exceptoId, cancellationToken);
    }

    private static ElementoCatalogo Resumen(T elemento) => new(elemento.Id, elemento.Nombre, elemento.Activo);
}

public sealed class GestionMarcas(IZapateriaDbContext db) : GestionCatalogoSimple<Marca>(db)
{
    protected override DbSet<Marca> Conjunto => Db.Marcas;
    protected override Error NoEncontrado => ErroresCatalogoBasico.MarcaNoEncontrada;
    protected override Error Repetido => ErroresCatalogoBasico.MarcaRepetida;
    protected override Marca Nuevo(string nombre) => new(nombre);
}

public sealed class GestionCategorias(IZapateriaDbContext db) : GestionCatalogoSimple<Categoria>(db)
{
    protected override DbSet<Categoria> Conjunto => Db.Categorias;
    protected override Error NoEncontrado => ErroresCatalogoBasico.CategoriaNoEncontrada;
    protected override Error Repetido => ErroresCatalogoBasico.CategoriaRepetida;
    protected override Categoria Nuevo(string nombre) => new(nombre);
}
