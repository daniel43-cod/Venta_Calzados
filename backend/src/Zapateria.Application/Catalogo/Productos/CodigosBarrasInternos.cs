using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Domain.Catalogo;

namespace Zapateria.Application.Catalogo.Productos;

/// <summary>
/// Da códigos de barras internos (EAN-13 con prefijo 2) libres, con el siguiente número de la secuencia de la base.
/// Revisa que nadie los use ya: alguien pudo escribir a mano o escanear uno que empiece con 2.
/// </summary>
public sealed class CodigosBarrasInternos(IZapateriaDbContext db, ICorrelativoCodigosBarras correlativo)
{
    /// <summary>Intentos para dar con un código libre antes de rendirse.</summary>
    public const int IntentosPorCodigo = 5;

    /// <param name="apartados">Códigos que ya se van a usar en la misma operación (aún no están en la base).</param>
    /// <returns>El código libre, o null si tras varios intentos todos estaban ocupados.</returns>
    public async Task<string?> LibreAsync(IReadOnlySet<string> apartados, CancellationToken cancellationToken)
    {
        for (var intento = 0; intento < IntentosPorCodigo; intento++)
        {
            var codigo = CodigoBarras.GenerarInterno(await correlativo.SiguienteAsync(cancellationToken));
            if (!apartados.Contains(codigo) && !await db.ProductoVariantes.AnyAsync(v => v.CodigoBarras == codigo, cancellationToken))
            {
                return codigo;
            }
        }

        return null;
    }
}
