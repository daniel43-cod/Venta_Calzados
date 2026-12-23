using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Infrastructure.Persistence.Configuraciones;

internal sealed class PermisoConfiguracion : IEntityTypeConfiguration<Permiso>
{
    public const int CodigoLongitudMaxima = 50;

    public void Configure(EntityTypeBuilder<Permiso> builder)
    {
        builder.ToTable("permisos");
        builder.HasKey(p => p.Codigo);
        builder.Property(p => p.Codigo).HasMaxLength(CodigoLongitudMaxima);
        builder.Property(p => p.Modulo).HasMaxLength(50).IsRequired();
        builder.Property(p => p.Descripcion).HasMaxLength(250).IsRequired();
    }
}

internal sealed class RolPermisoConfiguracion : IEntityTypeConfiguration<RolPermiso>
{
    public void Configure(EntityTypeBuilder<RolPermiso> builder)
    {
        builder.ToTable("rol_permisos");

        // La llave (rol_id, permiso_codigo) ya indexa rol_id y evita repetir un permiso en el mismo rol.
        builder.HasKey(rp => new { rp.RolId, rp.PermisoCodigo });
        builder.Property(rp => rp.PermisoCodigo).HasMaxLength(PermisoConfiguracion.CodigoLongitudMaxima);

        // Índice de la clave foránea permiso_codigo (la llave compuesta no lo cubre por ir en segundo lugar).
        builder.HasIndex(rp => rp.PermisoCodigo);

        // Si un permiso sale del código, la sincronización lo retira y la base quita sus asignaciones.
        builder.HasOne<Permiso>()
            .WithMany()
            .HasForeignKey(rp => rp.PermisoCodigo)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
