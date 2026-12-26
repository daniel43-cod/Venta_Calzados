using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Zapateria.Domain.Catalogo;

namespace Zapateria.Infrastructure.Persistence.Configuraciones;

internal sealed class MarcaConfiguracion : IEntityTypeConfiguration<Marca>
{
    public void Configure(EntityTypeBuilder<Marca> builder) => builder.ConfigurarCatalogoSimple("marcas");
}

internal sealed class CategoriaConfiguracion : IEntityTypeConfiguration<Categoria>
{
    public void Configure(EntityTypeBuilder<Categoria> builder) => builder.ConfigurarCatalogoSimple("categorias");
}

internal static class ConfiguracionCatalogoSimple
{
    /// <summary>Marcas y categorías: nombre único sin distinguir mayúsculas ("Nike" = "nike") y estado.</summary>
    public static void ConfigurarCatalogoSimple<T>(this EntityTypeBuilder<T> builder, string tabla) where T : CatalogoSimple
    {
        builder.ToTable(tabla, t =>
        {
            t.HasCheckConstraint($"ck_{tabla}_nombre_no_vacio", "char_length(btrim(nombre)) > 0");
            t.HasCheckConstraint($"ck_{tabla}_nombre_largo", $"char_length(nombre) <= {CatalogoSimple.NombreLongitudMaxima}");
        });
        builder.ConfigurarEntidad();

        builder.Property(e => e.Nombre).HasColumnType("citext").IsRequired();
        builder.Property(e => e.Activo).IsRequired();

        // Índice único: lo exige la regla "no se repite el nombre", y sirve para buscar por nombre.
        builder.HasIndex(e => e.Nombre).IsUnique();
    }
}
