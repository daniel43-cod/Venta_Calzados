using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Zapateria.Domain.Catalogo;
using Zapateria.Domain.Common;

namespace Zapateria.Infrastructure.Persistence.Configuraciones;

internal sealed class ProductoVarianteConfiguracion : IEntityTypeConfiguration<ProductoVariante>
{
    private const string Medida = "IS NULL OR ({0} > 0 AND {0} <= 100)";

    public void Configure(EntityTypeBuilder<ProductoVariante> builder)
    {
        builder.ToTable("producto_variantes", t =>
        {
            t.HasCheckConstraint("ck_producto_variantes_sku", $"sku ~ '{Sku.PatronSql}'");
            t.HasCheckConstraint("ck_producto_variantes_codigo_barras", $"codigo_barras IS NULL OR codigo_barras ~ '{CodigoBarras.PatronSql}'");
            t.HasCheckConstraint(
                "ck_producto_variantes_origen_codigo_barras",
                $"origen_codigo_barras IS NULL OR origen_codigo_barras IN ({ConversionesEnum.ValoresSql<OrigenCodigoBarras>()})");
            t.HasCheckConstraint("ck_producto_variantes_codigo_con_origen", "(codigo_barras IS NULL) = (origen_codigo_barras IS NULL)");
            t.HasCheckConstraint("ck_producto_variantes_precio", "precio > 0");
            t.HasCheckConstraint("ck_producto_variantes_existencia_minima", "existencia_minima >= 0");
            t.HasCheckConstraint("ck_producto_variantes_largo_plantilla", "largo_plantilla_cm " + string.Format(Medida, "largo_plantilla_cm"));
            t.HasCheckConstraint("ck_producto_variantes_alto", "alto_cm " + string.Format(Medida, "alto_cm"));
            t.HasCheckConstraint("ck_producto_variantes_ancho", "ancho_cm " + string.Format(Medida, "ancho_cm"));
        });
        builder.ConfigurarEntidad();

        builder.Property(v => v.Sku).HasMaxLength(Sku.LongitudMaxima).IsRequired();
        builder.Property(v => v.CodigoBarras).HasMaxLength(CodigoBarras.LongitudMaxima);
        builder.Property(v => v.OrigenCodigoBarras).ConvertirATextoEnMinusculas(12);
        builder.Property(v => v.Precio).HasPrecision(Dinero.Precision, Dinero.Escala).IsRequired();
        builder.Property(v => v.ExistenciaMinima).IsRequired();
        builder.Property(v => v.Activo).IsRequired();

        builder.ComplexProperty(v => v.Medidas, medidas =>
        {
            medidas.Property(m => m.LargoPlantillaCm).HasColumnName("largo_plantilla_cm").HasPrecision(5, 2);
            medidas.Property(m => m.AltoCm).HasColumnName("alto_cm").HasPrecision(5, 2);
            medidas.Property(m => m.AnchoCm).HasColumnName("ancho_cm").HasPrecision(5, 2);
            medidas.Property(m => m.Descripcion).HasColumnName("descripcion_medidas").HasMaxLength(Medidas.DescripcionLongitudMaxima);
        });

        // Único que exige la regla; además, el SKU se busca al teclearlo.
        builder.HasIndex(v => v.Sku).IsUnique();

        // El código de barras no tiene índice aquí: lo cubre la restricción de exclusión
        // ex_producto_variantes_codigo_barras (migración CodigoBarrasPorProducto). Impide que dos productos compartan
        // un código (sus tallas sí pueden) y su índice GiST responde la búsqueda de cada escaneo.
        // EF Core no modela restricciones de exclusión: vive solo en la migración.

        // Búsqueda por parte del SKU ("NEG-40"): mismo motivo que el nombre del producto.
        builder.HasIndex(v => v.Sku, "ix_producto_variantes_sku_trgm")
            .HasMethod("gin")
            .HasOperators("gin_trgm_ops")
            .HasDatabaseName("ix_producto_variantes_sku_trgm");

        // Una variante por producto + talla. Empieza por producto_id, así también sirve de índice a esa clave foránea.
        builder.HasIndex(v => new { v.ProductoId, v.TallaId }).IsUnique();

        builder.HasOne(v => v.Talla).WithMany().HasForeignKey(v => v.TallaId).OnDelete(DeleteBehavior.Restrict);

        // Índice de la clave foránea talla_id (también responde "¿esta talla está en uso?").
        builder.HasIndex(v => v.TallaId, "ix_producto_variantes_talla_id");
    }
}
