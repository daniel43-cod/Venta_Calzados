using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Zapateria.Domain.Catalogo;

namespace Zapateria.Infrastructure.Persistence.Configuraciones;

internal sealed class ProductoImagenConfiguracion : IEntityTypeConfiguration<ProductoImagen>
{
    public void Configure(EntityTypeBuilder<ProductoImagen> builder)
    {
        builder.ToTable("producto_imagenes", t =>
        {
            t.HasCheckConstraint("ck_producto_imagenes_clave_no_vacia", "char_length(btrim(clave)) > 0");
            t.HasCheckConstraint("ck_producto_imagenes_orden", "orden > 0");
            t.HasCheckConstraint("ck_producto_imagenes_principal_activa", "NOT es_principal OR activo");
        });
        builder.ConfigurarEntidad();

        builder.Property(i => i.Clave).HasMaxLength(ProductoImagen.ClaveLongitudMaxima).IsRequired();
        builder.Property(i => i.Orden).IsRequired();
        builder.Property(i => i.EsPrincipal).IsRequired();
        builder.Property(i => i.Activo).IsRequired();

        // Cada archivo de S3 pertenece a una sola imagen.
        builder.HasIndex(i => i.Clave).IsUnique();

        // Índice de la clave foránea producto_id: se cargan las fotos de un producto en cada detalle y listado.
        builder.HasIndex(i => i.ProductoId, "ix_producto_imagenes_producto_id");

        // Una sola foto principal por producto (la miniatura de los listados).
        builder.HasIndex(i => i.ProductoId, "ux_producto_imagenes_una_principal")
            .IsUnique()
            .HasFilter("es_principal")
            .HasDatabaseName("ux_producto_imagenes_una_principal");

        builder.HasOne<Color>().WithMany().HasForeignKey(i => i.ColorId).OnDelete(DeleteBehavior.Restrict);

        // Índice de la clave foránea color_id (fotos por color en el detalle).
        builder.HasIndex(i => i.ColorId, "ix_producto_imagenes_color_id");
    }
}
