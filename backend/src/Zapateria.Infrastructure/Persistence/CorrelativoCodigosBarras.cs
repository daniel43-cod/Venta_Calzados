using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;

namespace Zapateria.Infrastructure.Persistence;

/// <summary>
/// Pide el siguiente valor a la secuencia de PostgreSQL. nextval nunca entrega el mismo número dos veces,
/// aunque dos personas generen códigos al mismo tiempo. El nombre de la secuencia es una constante, no una entrada.
/// </summary>
internal sealed class CorrelativoCodigosBarras(ZapateriaDbContext db) : ICorrelativoCodigosBarras
{
    private const string Consulta = $"SELECT nextval('{ZapateriaDbContext.NombreSecuenciaCodigosBarras}') AS \"Value\"";

    public Task<long> SiguienteAsync(CancellationToken cancellationToken) =>
        db.Database.SqlQueryRaw<long>(Consulta).SingleAsync(cancellationToken);
}
