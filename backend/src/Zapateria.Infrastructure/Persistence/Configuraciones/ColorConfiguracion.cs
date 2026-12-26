using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Zapateria.Domain.Catalogo;

namespace Zapateria.Infrastructure.Persistence.Configuraciones;

internal sealed class ColorConfiguracion : IEntityTypeConfiguration<Color>
{
    public void Configure(EntityTypeBuilder<Color> builder)
    {
        builder.ToTable("colores", t =>
        {
            t.HasCheckConstraint("ck_colores_nombre_no_vacio", "char_length(btrim(nombre)) > 0");
            t.HasCheckConstraint("ck_colores_nombre_largo", $"char_length(nombre) <= {Color.NombreLongitudMaxima}");
            t.HasCheckConstraint("ck_colores_abreviatura", $"abreviatura ~ '{Color.PatronAbreviaturaSql}'");
            t.HasCheckConstraint("ck_colores_hex", $"hex IS NULL OR hex ~ '{Color.PatronHexSql}'");
        });
        builder.ConfigurarEntidad();

        builder.Property(c => c.Nombre).HasColumnType("citext").IsRequired();
        builder.Property(c => c.Abreviatura).HasMaxLength(Color.AbreviaturaLongitudMaxima).IsRequired();
        builder.Property(c => c.Hex).HasMaxLength(7).IsFixedLength();
        builder.Property(c => c.Activo).IsRequired();

        // Únicos que exige la regla: el nombre, y la abreviatura porque forma parte del SKU.
        builder.HasIndex(c => c.Nombre).IsUnique();
        builder.HasIndex(c => c.Abreviatura).IsUnique();
    }
}
