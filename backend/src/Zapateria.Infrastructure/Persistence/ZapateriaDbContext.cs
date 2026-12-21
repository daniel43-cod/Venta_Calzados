using Microsoft.EntityFrameworkCore;

namespace Zapateria.Infrastructure.Persistence;

public class ZapateriaDbContext(DbContextOptions<ZapateriaDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Las configuraciones de cada tabla viven en clases IEntityTypeConfiguration
        // dentro de Persistence/Configuraciones y se cargan aquí.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ZapateriaDbContext).Assembly);
    }
}
