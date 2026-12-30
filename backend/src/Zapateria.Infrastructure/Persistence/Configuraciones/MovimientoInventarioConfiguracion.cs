using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Zapateria.Domain.Catalogo;
using Zapateria.Domain.Common;
using Zapateria.Domain.Compras;
using Zapateria.Domain.Inventario;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Infrastructure.Persistence.Configuraciones;

/// <summary>
/// El historial del inventario. Además de estos CHECK, la migración agrega un trigger que rechaza todo UPDATE y DELETE.
/// </summary>
internal sealed class MovimientoInventarioConfiguracion : IEntityTypeConfiguration<MovimientoInventario>
{
    public void Configure(EntityTypeBuilder<MovimientoInventario> builder)
    {
        builder.ToTable("movimientos_inventario", t =>
        {
            t.HasCheckConstraint("ck_movimientos_inventario_tipo", $"tipo IN ({ConversionesEnum.ValoresSql<TipoMovimiento>()})");
            t.HasCheckConstraint("ck_movimientos_inventario_cantidad", "cantidad <> 0");
            t.HasCheckConstraint("ck_movimientos_inventario_compra_entra", "tipo <> 'compra' OR cantidad > 0");
            t.HasCheckConstraint("ck_movimientos_inventario_costo_unitario", "costo_unitario >= 0");
            t.HasCheckConstraint("ck_movimientos_inventario_existencia_despues", "existencia_despues >= 0");
            // Lo que viene de una compra (entrar al confirmarla o salir al anularla) siempre dice de cuál.
            t.HasCheckConstraint("ck_movimientos_inventario_compra_id", "tipo NOT IN ('compra', 'anulacion') OR compra_id IS NOT NULL");
        });
        builder.ConfigurarEntidad();

        builder.Property(m => m.Tipo).ConvertirATextoEnMinusculas(12);
        builder.Property(m => m.Cantidad).IsRequired();
        builder.Property(m => m.CostoUnitario).HasPrecision(Dinero.Precision, Dinero.Escala).IsRequired();
        builder.Property(m => m.ExistenciaDespues).IsRequired();
        builder.Property(m => m.Motivo).HasMaxLength(MovimientoInventario.MotivoLongitudMaxima);

        // Quién movió el inventario es parte del registro (regla de negocio), no solo auditoría: aquí creado_por es
        // obligatorio y apunta a usuarios. Sin usuario en sesión, la base rechaza el movimiento.
        builder.Property(m => m.CreadoPor).IsRequired();
        builder.HasOne<Usuario>().WithMany().HasForeignKey(m => m.CreadoPor).OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ProductoVariante>().WithMany().HasForeignKey(m => m.ProductoVarianteId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Compra>().WithMany().HasForeignKey(m => m.CompraId).OnDelete(DeleteBehavior.Restrict);

        // Historial de una talla, del más reciente al más viejo. Empieza por producto_variante_id: también es el índice
        // de esa clave foránea.
        builder.HasIndex(m => new { m.ProductoVarianteId, m.CreadoEn });

        // Índice de la clave foránea compra_id (también responde "¿qué movió esta compra?").
        builder.HasIndex(m => m.CompraId);

        // Índice de la clave foránea creado_por (también responde "¿qué movió este usuario?").
        builder.HasIndex(m => m.CreadoPor);
    }
}
