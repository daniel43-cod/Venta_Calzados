using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Zapateria.Domain.Catalogo;

namespace Zapateria.Infrastructure.Persistence.Configuraciones;

internal sealed class TallaConfiguracion : IEntityTypeConfiguration<Talla>
{
    public void Configure(EntityTypeBuilder<Talla> builder)
    {
        builder.ToTable("tallas", t =>
        {
            t.HasCheckConstraint("ck_tallas_sistema", $"sistema IN ({ConversionesEnum.ValoresSql<SistemaTalla>()})");
            t.HasCheckConstraint("ck_tallas_valor", $"valor ~ '{Talla.PatronValorSql}'");
        });
        builder.ConfigurarEntidad();

        builder.Property(t => t.Sistema).ConvertirATextoEnMinusculas(2);
        builder.Property(t => t.Valor).HasMaxLength(Talla.ValorLongitudMaxima).IsRequired();
        builder.Property(t => t.Orden).IsRequired();
        builder.Property(t => t.Activo).IsRequired();
        builder.Ignore(t => t.Etiqueta);
        builder.Ignore(t => t.CodigoParaSku);

        // Único que exige la regla: la misma talla no se repite dentro de un sistema (40 EU y US 40 son distintas).
        builder.HasIndex(t => new { t.Sistema, t.Valor }).IsUnique();
    }
}
