using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Zapateria.Domain.Catalogo;
using Zapateria.Domain.Common;
using Zapateria.Domain.Inventario;

namespace Zapateria.Infrastructure.Persistence.Configuraciones;

internal sealed class ExistenciaConfiguracion : IEntityTypeConfiguration<Existencia>
{
    public void Configure(EntityTypeBuilder<Existencia> builder)
    {
        builder.ToTable("existencias", t =>
        {
            // El candado de la base: aunque el código fallara, nunca queda una existencia negativa.
            t.HasCheckConstraint("ck_existencias_cantidad", "cantidad >= 0");
            t.HasCheckConstraint("ck_existencias_costo_promedio", "costo_promedio >= 0");
        });
        builder.ConfigurarEntidad();

        builder.Property(e => e.Cantidad).IsRequired();
        builder.Property(e => e.CostoPromedio).HasPrecision(Dinero.Precision, Dinero.Escala).IsRequired();

        // Nace con la talla, en el mismo guardado (ProductoVariante la crea).
        builder.HasOne<ProductoVariante>()
            .WithOne(v => v.Existencia)
            .HasForeignKey<Existencia>(e => e.ProductoVarianteId)
            .OnDelete(DeleteBehavior.Restrict);

        // Una sola por talla. También es el índice de la clave foránea y el que usa el bloqueo FOR UPDATE.
        builder.HasIndex(e => e.ProductoVarianteId).IsUnique();
    }
}
