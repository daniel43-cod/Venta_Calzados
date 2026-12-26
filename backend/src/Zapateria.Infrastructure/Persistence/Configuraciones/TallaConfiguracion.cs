using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Zapateria.Domain.Catalogo;

namespace Zapateria.Infrastructure.Persistence.Configuraciones;

internal sealed class TallaConfiguracion : IEntityTypeConfiguration<Talla>
{
    public void Configure(EntityTypeBuilder<Talla> builder)
    {
        builder.ToTable("tallas", t =>
            t.HasCheckConstraint("ck_tallas_numero", $"numero BETWEEN {Talla.NumeroMinimo} AND {Talla.NumeroMaximo}"));
        builder.ConfigurarEntidad();

        builder.Property(t => t.Numero).IsRequired();
        builder.Property(t => t.Activo).IsRequired();
        builder.Ignore(t => t.CodigoParaSku);

        // Único que exige la regla: cada talla existe una sola vez. También ordena la lista (17, 18 … 46).
        builder.HasIndex(t => t.Numero).IsUnique();
    }
}
