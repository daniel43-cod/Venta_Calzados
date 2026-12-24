using Microsoft.EntityFrameworkCore;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Application.Abstracciones;

/// <summary>
/// Acceso a datos para los casos de uso. Lo implementa el DbContext de Infrastructure;
/// Application solo conoce los conjuntos de entidades, nunca PostgreSQL.
/// </summary>
public interface IZapateriaDbContext
{
    DbSet<Usuario> Usuarios { get; }
    DbSet<Rol> Roles { get; }
    DbSet<Permiso> Permisos { get; }
    DbSet<TokenRefresco> TokensRefresco { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
