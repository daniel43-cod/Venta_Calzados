using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Zapateria.Domain.Common;

namespace Zapateria.Infrastructure.Persistence.Configuraciones;

internal static class ConfiguracionAuditoria
{
    /// <summary>
    /// Columnas comunes de <see cref="Entidad"/>. creado_por y actualizado_por son datos de auditoría,
    /// no relaciones: no llevan clave foránea para no atar cada tabla a usuarios ni crear un índice por columna.
    /// </summary>
    public static void ConfigurarEntidad<T>(this EntityTypeBuilder<T> builder) where T : Entidad
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).UseIdentityByDefaultColumn();
        builder.Property(e => e.CreadoEn).IsRequired();
    }
}
