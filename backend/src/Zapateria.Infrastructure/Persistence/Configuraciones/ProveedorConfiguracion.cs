using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Zapateria.Domain.Common;
using Zapateria.Domain.Compras;

namespace Zapateria.Infrastructure.Persistence.Configuraciones;

internal sealed class ProveedorConfiguracion : IEntityTypeConfiguration<Proveedor>
{
    public void Configure(EntityTypeBuilder<Proveedor> builder)
    {
        builder.ToTable("proveedores", t =>
        {
            t.HasCheckConstraint("ck_proveedores_nombre_no_vacio", "char_length(btrim(nombre)) > 0");
            t.HasCheckConstraint("ck_proveedores_nombre_largo", $"char_length(nombre) <= {Proveedor.NombreLongitudMaxima}");
            // El dígito verificador se comprueba en la API; la base asegura la forma guardada (limpia y en mayúsculas).
            t.HasCheckConstraint("ck_proveedores_nit", $"nit ~ '{Nit.PatronSql}'");
            t.HasCheckConstraint("ck_proveedores_telefono", $"telefono ~ '{Telefono.PatronSql}'");
        });
        builder.ConfigurarEntidad();

        builder.Property(p => p.Nombre).HasColumnType("citext").IsRequired();
        builder.Property(p => p.Nit).HasMaxLength(Nit.LongitudMaxima);
        builder.Property(p => p.Telefono).HasMaxLength(Telefono.Longitud).IsFixedLength();
        builder.Property(p => p.Correo).HasMaxLength(Proveedor.CorreoLongitudMaxima);
        builder.Property(p => p.Direccion).HasMaxLength(Proveedor.DireccionLongitudMaxima);
        builder.Property(p => p.Activo).IsRequired();

        // Índice único: lo exige la regla "no se repite el nombre", y sirve para buscar y ordenar por nombre.
        // El NIT no lleva índice: se puede repetir y los proveedores son pocos (la búsqueda por parte del NIT no lo usaría).
        builder.HasIndex(p => p.Nombre).IsUnique();
    }
}
