using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Zapateria.Domain.Catalogo;
using Zapateria.Domain.Compras;
using Zapateria.Domain.Inventario;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Application.Abstracciones;

/// <summary>
/// Acceso a datos para los casos de uso. Lo implementa el DbContext de Infrastructure;
/// Application solo conoce los conjuntos de entidades, nunca PostgreSQL.
/// </summary>
public interface IZapateriaDbContext
{
    DbSet<Usuario> Usuarios { get; }
    DbSet<Rol> Roles { get; }
    DbSet<Permiso> Permisos { get; }
    DbSet<TokenRefresco> TokensRefresco { get; }
    DbSet<Marca> Marcas { get; }
    DbSet<Categoria> Categorias { get; }
    DbSet<Talla> Tallas { get; }
    DbSet<Producto> Productos { get; }
    DbSet<ProductoVariante> ProductoVariantes { get; }
    DbSet<ProductoImagen> ProductoImagenes { get; }
    DbSet<Existencia> Existencias { get; }
    DbSet<MovimientoInventario> MovimientosInventario { get; }
    DbSet<Proveedor> Proveedores { get; }
    DbSet<Compra> Compras { get; }
    DbSet<CompraDetalle> CompraDetalles { get; }
    DbSet<RevisionInventario> RevisionesInventario { get; }
    DbSet<DiferenciaInventario> DiferenciasInventario { get; }

    /// <summary>Para transacciones explícitas (operaciones de varios pasos que deben quedar completas o no quedar).</summary>
    DatabaseFacade Database { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
