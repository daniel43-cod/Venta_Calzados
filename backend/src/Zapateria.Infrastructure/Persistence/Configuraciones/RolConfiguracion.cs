using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Infrastructure.Persistence.Configuraciones;

internal sealed class RolConfiguracion : IEntityTypeConfiguration<Rol>
{
    /// <summary>Los dos roles de sistema nacen con la migración, con id fijo, para que la base pueda referirse a ellos.</summary>
    public const long IdSuperadministrador = 1;
    public const long IdAdministrador = 2;
    private const long PrimerIdLibre = 3;

    private static readonly DateTime FechaSiembra = new(2026, 12, 23, 0, 0, 0, DateTimeKind.Utc);

    public void Configure(EntityTypeBuilder<Rol> builder)
    {
        builder.ToTable("roles", t =>
        {
            t.HasCheckConstraint("ck_roles_tipo", "tipo IN ('normal', 'admin', 'superadmin')");
            t.HasCheckConstraint("ck_roles_nombre_no_vacio", "char_length(btrim(nombre)) > 0");
            t.HasCheckConstraint("ck_roles_nombre_largo", $"char_length(nombre) <= {Rol.NombreLongitudMaxima}");
        });
        builder.ConfigurarEntidad();

        // La semilla usa los ids 1 y 2: la identidad empieza después para no chocar con ellos.
        builder.Property(r => r.Id).HasIdentityOptions(startValue: PrimerIdLibre);

        // citext: el nombre único no distingue mayúsculas ("Vendedor" = "vendedor").
        builder.Property(r => r.Nombre).HasColumnType("citext").IsRequired();
        builder.Property(r => r.Descripcion).HasMaxLength(Rol.DescripcionLongitudMaxima);
        builder.Property(r => r.Tipo)
            .HasConversion(t => t.ToString().ToLowerInvariant(), v => Enum.Parse<TipoRol>(v, true))
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(r => r.Activo).IsRequired();
        builder.Ignore(r => r.EsDeSistema);

        // Índice único: lo exige la regla "nombre de rol único", y sirve para buscar por nombre.
        builder.HasIndex(r => r.Nombre).IsUnique();

        // Índice único parcial: a lo sumo un rol de cada tipo de sistema (un Superadministrador y un Administrador).
        builder.HasIndex(r => r.Tipo, "ux_roles_tipo_de_sistema")
            .IsUnique()
            .HasFilter("tipo <> 'normal'")
            .HasDatabaseName("ux_roles_tipo_de_sistema");

        builder.HasMany(r => r.Permisos)
            .WithOne()
            .HasForeignKey(rp => rp.RolId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(r => r.Permisos).HasField("_permisos");

        builder.HasData(DatosDeSistema(IdSuperadministrador, Rol.CrearSuperadministrador()), DatosDeSistema(IdAdministrador, Rol.CrearAdministrador()));
    }

    private static object DatosDeSistema(long id, Rol rol) => new
    {
        Id = id,
        rol.Nombre,
        rol.Descripcion,
        rol.Tipo,
        rol.Activo,
        CreadoEn = FechaSiembra,
    };
}
