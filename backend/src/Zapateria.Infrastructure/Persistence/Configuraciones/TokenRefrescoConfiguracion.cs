using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Infrastructure.Persistence.Configuraciones;

internal sealed class TokenRefrescoConfiguracion : IEntityTypeConfiguration<TokenRefresco>
{
    /// <summary>SHA-256 en hexadecimal: 64 caracteres.</summary>
    public const int TokenHashLongitud = 64;

    public void Configure(EntityTypeBuilder<TokenRefresco> builder)
    {
        builder.ToTable("tokens_refresco", t =>
            t.HasCheckConstraint("ck_tokens_refresco_expira_despues", "expira_en > creado_en"));
        builder.ConfigurarEntidad();

        builder.Property(t => t.TokenHash).HasMaxLength(TokenHashLongitud).IsFixedLength().IsRequired();
        builder.Property(t => t.ExpiraEn).IsRequired();
        builder.Ignore(t => t.EstaRevocado);

        // Único: cada renovación busca el token por su hash.
        builder.HasIndex(t => t.TokenHash).IsUnique();

        // Clave foránea usuario_id e índice: para revocar todas las sesiones de un usuario.
        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(t => t.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(t => t.UsuarioId);
    }
}
