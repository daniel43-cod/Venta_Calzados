using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Zapateria.Domain.Catalogo;
using Zapateria.Domain.Common;

namespace Zapateria.Infrastructure.Persistence.Configuraciones;

internal sealed class ProductoConfiguracion : IEntityTypeConfiguration<Producto>
{
    public void Configure(EntityTypeBuilder<Producto> builder)
    {
        builder.ToTable("productos", t =>
        {
            t.HasCheckConstraint("ck_productos_nombre_no_vacio", "char_length(btrim(nombre)) > 0");
            t.HasCheckConstraint("ck_productos_codigo", $"codigo ~ '{Producto.PatronCodigoSql}'");
            t.HasCheckConstraint("ck_productos_genero", $"genero IN ({ConversionesEnum.ValoresSql<Genero>()})");
            t.HasCheckConstraint("ck_productos_precio_base", "precio_base > 0");
            t.HasCheckConstraint("ck_productos_peso_lb", "peso_lb IS NULL OR peso_lb > 0");
            t.HasCheckConstraint("ck_productos_publicado_en", "publicado = (publicado_en IS NOT NULL)");
            t.HasCheckConstraint("ck_productos_publicado_activo", "NOT publicado OR activo");
        });
        builder.ConfigurarEntidad();

        builder.Property(p => p.Nombre).HasMaxLength(Producto.NombreLongitudMaxima).IsRequired();
        builder.Property(p => p.Codigo).HasMaxLength(Producto.CodigoLongitudMaxima).IsRequired();
        builder.Property(p => p.Genero).ConvertirATextoEnMinusculas(10);
        builder.Property(p => p.Descripcion).HasMaxLength(Producto.DescripcionLongitudMaxima);
        builder.Property(p => p.PrecioBase).HasPrecision(Dinero.Precision, Dinero.Escala).IsRequired();
        builder.Property(p => p.PesoLb).HasPrecision(4, 2);
        builder.Property(p => p.Publicado).IsRequired();
        builder.Property(p => p.Activo).IsRequired();

        // Único que exige la regla: el código es el prefijo del SKU de sus variantes.
        builder.HasIndex(p => p.Codigo).IsUnique();

        // Búsqueda por parte del nombre sin distinguir mayúsculas: índice de trigramas sobre lower(nombre), que sirve a
        // lower(nombre) LIKE '%texto%' (lo que genera EF). Es un índice de expresión, que EF no modela: lo crea
        // la migración BusquedaNombreProductos con SQL.

        builder.HasOne(p => p.Marca).WithMany().HasForeignKey(p => p.MarcaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.Categoria).WithMany().HasForeignKey(p => p.CategoriaId).OnDelete(DeleteBehavior.Restrict);

        // Índices de las claves foráneas; además son los filtros de la lista de productos.
        builder.HasIndex(p => p.MarcaId, "ix_productos_marca_id");
        builder.HasIndex(p => p.CategoriaId, "ix_productos_categoria_id");

        builder.HasMany(p => p.Variantes).WithOne().HasForeignKey(v => v.ProductoId).OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(p => p.Variantes).HasField("_variantes");

        builder.HasMany(p => p.Imagenes).WithOne().HasForeignKey(i => i.ProductoId).OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(p => p.Imagenes).HasField("_imagenes");
    }
}
