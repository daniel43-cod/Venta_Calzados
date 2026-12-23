using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Zapateria.Domain.Common;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Infrastructure.Persistence.Configuraciones;

internal sealed class UsuarioConfiguracion : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("usuarios", t =>
        {
            t.HasCheckConstraint("ck_usuarios_telefono", $"telefono ~ '{Telefono.PatronSql}'");
            t.HasCheckConstraint("ck_usuarios_nombre_usuario", $"nombre_usuario ~ '{NombreUsuario.PatronSql}'");
            t.HasCheckConstraint("ck_usuarios_nombre_no_vacio", "char_length(btrim(nombre)) > 0");
            t.HasCheckConstraint("ck_usuarios_apellido_no_vacio", "char_length(btrim(apellido)) > 0");
            t.HasCheckConstraint("ck_usuarios_intentos_fallidos", "intentos_fallidos >= 0");
        });
        builder.ConfigurarEntidad();

        builder.Property(u => u.Nombre).HasMaxLength(Usuario.NombreLongitudMaxima).IsRequired();
        builder.Property(u => u.Apellido).HasMaxLength(Usuario.ApellidoLongitudMaxima).IsRequired();
        builder.Property(u => u.Telefono).HasMaxLength(Telefono.Longitud).IsFixedLength().IsRequired();
        builder.Property(u => u.NombreUsuario).HasMaxLength(NombreUsuario.LongitudMaxima).IsRequired();
        builder.Property(u => u.PasswordHash).IsRequired();
        builder.Property(u => u.Activo).IsRequired();
        builder.Property(u => u.IntentosFallidos).IsRequired();

        // Únicos que exige la regla; además el nombre de usuario se busca en cada inicio de sesión.
        builder.HasIndex(u => u.NombreUsuario).IsUnique();
        builder.HasIndex(u => u.Telefono).IsUnique();

        builder.HasOne(u => u.Rol)
            .WithMany()
            .HasForeignKey(u => u.RolId)
            .OnDelete(DeleteBehavior.Restrict);

        // Índice de la clave foránea rol_id (también responde "¿el rol tiene usuarios activos?").
        builder.HasIndex(u => u.RolId, "ix_usuarios_rol_id");

        // Un solo superadministrador: solo puede haber un usuario con el rol de sistema Superadministrador.
        builder.HasIndex(u => u.RolId, "ux_usuarios_un_superadmin")
            .IsUnique()
            .HasFilter($"rol_id = {RolConfiguracion.IdSuperadministrador}")
            .HasDatabaseName("ux_usuarios_un_superadmin");
    }
}
