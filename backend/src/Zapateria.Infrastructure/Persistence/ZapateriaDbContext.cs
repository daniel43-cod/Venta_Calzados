using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Infrastructure.Persistence;

public class ZapateriaDbContext(DbContextOptions<ZapateriaDbContext> options) : DbContext(options), IZapateriaDbContext
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Rol> Roles => Set<Rol>();
    public DbSet<Permiso> Permisos => Set<Permiso>();
    public DbSet<TokenRefresco> TokensRefresco => Set<TokenRefresco>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("citext");

        // Las configuraciones de cada tabla viven en clases IEntityTypeConfiguration
        // dentro de Persistence/Configuraciones y se cargan aquí.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ZapateriaDbContext).Assembly);
    }
}
