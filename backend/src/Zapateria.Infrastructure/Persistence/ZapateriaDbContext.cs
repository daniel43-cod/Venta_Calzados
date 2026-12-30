using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Domain.Catalogo;
using Zapateria.Domain.Compras;
using Zapateria.Domain.Inventario;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Infrastructure.Persistence;

public class ZapateriaDbContext(DbContextOptions<ZapateriaDbContext> options) : DbContext(options), IZapateriaDbContext
{
    public const string NombreSecuenciaCodigosBarras = "codigos_barras_internos";
    public const string NombreSecuenciaCompras = "compras_numero";

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Rol> Roles => Set<Rol>();
    public DbSet<Permiso> Permisos => Set<Permiso>();
    public DbSet<TokenRefresco> TokensRefresco => Set<TokenRefresco>();
    public DbSet<Marca> Marcas => Set<Marca>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Talla> Tallas => Set<Talla>();
    public DbSet<Producto> Productos => Set<Producto>();
    public DbSet<ProductoVariante> ProductoVariantes => Set<ProductoVariante>();
    public DbSet<ProductoImagen> ProductoImagenes => Set<ProductoImagen>();
    public DbSet<Existencia> Existencias => Set<Existencia>();
    public DbSet<MovimientoInventario> MovimientosInventario => Set<MovimientoInventario>();
    public DbSet<Proveedor> Proveedores => Set<Proveedor>();
    public DbSet<Compra> Compras => Set<Compra>();
    public DbSet<CompraDetalle> CompraDetalles => Set<CompraDetalle>();
    public DbSet<RevisionInventario> RevisionesInventario => Set<RevisionInventario>();
    public DbSet<DiferenciaInventario> DiferenciasInventario => Set<DiferenciaInventario>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("citext");

        // pg_trgm: índices de trigramas para buscar por parte del nombre o del SKU.
        modelBuilder.HasPostgresExtension("pg_trgm");

        // btree_gist: la restricción de exclusión del código de barras compara texto y números con un índice GiST.
        modelBuilder.HasPostgresExtension("btree_gist");

        // Correlativo de los códigos de barras internos (EAN-13 con prefijo 2). Una secuencia no repite números
        // aunque dos personas generen códigos al mismo tiempo.
        modelBuilder.HasSequence<long>(NombreSecuenciaCodigosBarras).StartsAt(1).HasMax(CodigoBarras.CorrelativoMaximo);

        // Número de cada compra (C-000001). Lo asigna la base al guardar el borrador.
        modelBuilder.HasSequence<long>(NombreSecuenciaCompras).StartsAt(1);

        // Las configuraciones de cada tabla viven en clases IEntityTypeConfiguration
        // dentro de Persistence/Configuraciones y se cargan aquí.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ZapateriaDbContext).Assembly);
    }
}
