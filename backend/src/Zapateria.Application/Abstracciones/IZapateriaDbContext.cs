using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Zapateria.Domain.Catalogo;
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
    DbSet<Marca> Marcas { get; }
    DbSet<Categoria> Categorias { get; }
    DbSet<Color> Colores { get; }
    DbSet<Talla> Tallas { get; }
    DbSet<Producto> Productos { get; }
    DbSet<ProductoVariante> ProductoVariantes { get; }
    DbSet<ProductoImagen> ProductoImagenes { get; }

    /// <summary>Para transacciones explícitas (operaciones de varios pasos que deben quedar completas o no quedar).</summary>
    DatabaseFacade Database { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
