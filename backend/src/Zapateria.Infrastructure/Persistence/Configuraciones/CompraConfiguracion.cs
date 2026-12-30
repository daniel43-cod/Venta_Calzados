using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Zapateria.Domain.Catalogo;
using Zapateria.Domain.Common;
using Zapateria.Domain.Compras;

namespace Zapateria.Infrastructure.Persistence.Configuraciones;

internal sealed class CompraConfiguracion : IEntityTypeConfiguration<Compra>
{
    public void Configure(EntityTypeBuilder<Compra> builder)
    {
        builder.ToTable("compras", t =>
        {
            t.HasCheckConstraint("ck_compras_estado", $"estado IN ({ConversionesEnum.ValoresSql<EstadoCompra>()})");
            t.HasCheckConstraint("ck_compras_total", "total >= 0");
            t.HasCheckConstraint("ck_compras_confirmada_en", "estado <> 'confirmada' OR confirmada_en IS NOT NULL");
            t.HasCheckConstraint("ck_compras_anulada_en", "estado <> 'anulada' OR anulada_en IS NOT NULL");
        });
        builder.ConfigurarEntidad();

        builder.Property(c => c.Numero).HasDefaultValueSql($"nextval('{ZapateriaDbContext.NombreSecuenciaCompras}')").ValueGeneratedOnAdd();
        builder.Property(c => c.Fecha).IsRequired();
        builder.Property(c => c.NumeroDocumento).HasMaxLength(Compra.NumeroDocumentoLongitudMaxima);
        builder.Property(c => c.Estado).ConvertirATextoEnMinusculas(12);
        builder.Property(c => c.Total).HasPrecision(Dinero.Precision, Dinero.Escala).IsRequired();

        builder.HasOne(c => c.Proveedor).WithMany().HasForeignKey(c => c.ProveedorId).OnDelete(DeleteBehavior.Restrict);
        // ClientCascade: EF borra la línea que se quita de un borrador (aún no movió inventario); en la base la clave
        // foránea queda sin cascada, así que una compra nunca se borra junto con sus líneas.
        builder.HasMany(c => c.Detalles).WithOne().HasForeignKey(d => d.CompraId).OnDelete(DeleteBehavior.ClientCascade);
        builder.Navigation(c => c.Detalles).UsePropertyAccessMode(PropertyAccessMode.Field);

        // Único: es el número que ve la persona y por el que se busca una compra.
        builder.HasIndex(c => c.Numero).IsUnique();

        // Índice de la clave foránea proveedor_id (también responde "compras de este proveedor").
        builder.HasIndex(c => c.ProveedorId);

        // La lista y los reportes filtran y ordenan por fecha. El estado no lleva índice: son tres valores.
        builder.HasIndex(c => c.Fecha);
    }
}

internal sealed class CompraDetalleConfiguracion : IEntityTypeConfiguration<CompraDetalle>
{
    public void Configure(EntityTypeBuilder<CompraDetalle> builder)
    {
        builder.ToTable("compra_detalles", t =>
        {
            t.HasCheckConstraint("ck_compra_detalles_cantidad", $"cantidad BETWEEN 1 AND {Compra.CantidadMaximaPorTalla}");
            t.HasCheckConstraint("ck_compra_detalles_costo_unitario", "costo_unitario > 0");
            t.HasCheckConstraint("ck_compra_detalles_subtotal", "subtotal = cantidad * costo_unitario");
        });
        builder.ConfigurarEntidad();

        builder.Property(d => d.Cantidad).IsRequired();
        builder.Property(d => d.CostoUnitario).HasPrecision(Dinero.Precision, Dinero.Escala).IsRequired();
        builder.Property(d => d.Subtotal).HasPrecision(Dinero.Precision, Dinero.Escala).IsRequired();

        builder.HasOne<ProductoVariante>().WithMany().HasForeignKey(d => d.ProductoVarianteId).OnDelete(DeleteBehavior.Restrict);

        // Una sola línea por talla en cada compra. Empieza por compra_id: también es el índice de esa clave foránea.
        builder.HasIndex(d => new { d.CompraId, d.ProductoVarianteId }).IsUnique();

        // Índice de la clave foránea producto_variante_id (también responde "¿en qué compras vino esta talla?").
        builder.HasIndex(d => d.ProductoVarianteId);
    }
}
