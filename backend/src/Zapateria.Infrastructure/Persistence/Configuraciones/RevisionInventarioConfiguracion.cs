using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Zapateria.Domain.Catalogo;
using Zapateria.Domain.Inventario;

namespace Zapateria.Infrastructure.Persistence.Configuraciones;

/// <summary>Revisiones del inventario: una fila por revisión (cada noche, o cuando alguien la pide) y sus diferencias.</summary>
internal sealed class RevisionInventarioConfiguracion : IEntityTypeConfiguration<RevisionInventario>
{
    public void Configure(EntityTypeBuilder<RevisionInventario> builder)
    {
        builder.ToTable("revisiones_inventario", t =>
        {
            t.HasCheckConstraint("ck_revisiones_inventario_tallas_revisadas", "tallas_revisadas >= 0");
            // La nocturna no tiene usuario; la que se pide desde el panel siempre dice quién la pidió.
            t.HasCheckConstraint("ck_revisiones_inventario_quien", "automatica = (creado_por IS NULL)");
        });
        builder.ConfigurarEntidad();

        builder.Property(r => r.Automatica).IsRequired();
        builder.Property(r => r.TallasRevisadas).IsRequired();

        // Nunca se borran: la clave foránea queda sin cascada.
        builder.HasMany(r => r.Diferencias).WithOne().HasForeignKey(d => d.RevisionInventarioId).OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(r => r.Diferencias).UsePropertyAccessMode(PropertyAccessMode.Field);

        // Sin índices extra: la última revisión se busca por la clave primaria (id mayor).
    }
}

internal sealed class DiferenciaInventarioConfiguracion : IEntityTypeConfiguration<DiferenciaInventario>
{
    public void Configure(EntityTypeBuilder<DiferenciaInventario> builder)
    {
        builder.ToTable("diferencias_inventario");
        builder.ConfigurarEntidad();

        builder.Property(d => d.Existencia).IsRequired();
        builder.Property(d => d.SumaMovimientos).IsRequired();

        builder.HasOne<ProductoVariante>().WithMany().HasForeignKey(d => d.ProductoVarianteId).OnDelete(DeleteBehavior.Restrict);

        // Una talla aparece a lo sumo una vez por revisión. Empieza por revision_inventario_id: también es el índice de
        // esa clave foránea (las diferencias de una revisión).
        builder.HasIndex(d => new { d.RevisionInventarioId, d.ProductoVarianteId }).IsUnique();

        // Índice de la clave foránea producto_variante_id (también responde "¿esta talla tuvo diferencias antes?").
        builder.HasIndex(d => d.ProductoVarianteId);
    }
}
