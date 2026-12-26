using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Zapateria.Application.Abstracciones;
using Zapateria.Domain.Catalogo;

namespace Zapateria.Application.Catalogo;

public interface IInicializadorCatalogo
{
    Task EjecutarAsync(CancellationToken cancellationToken);
}

/// <summary>
/// En la primera instalación siembra las tallas más comunes, para no empezar con el catálogo vacío.
/// Solo actúa si la tabla está vacía: lo que el dueño edite o desactive después no se vuelve a tocar.
/// </summary>
public sealed class InicializadorCatalogo(IZapateriaDbContext db, ILogger<InicializadorCatalogo> logger) : IInicializadorCatalogo
{
    /// <summary>De la 17 (niño) a la 46 (adulto). Las que falten se agregan desde el panel.</summary>
    private const int PrimeraTalla = 17;
    private const int UltimaTalla = 46;

    public async Task EjecutarAsync(CancellationToken cancellationToken)
    {
        if (!await SembrarTallasSiFaltanAsync(cancellationToken))
        {
            return;
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Primera instalación: se sembraron las tallas de la {Primera} a la {Ultima}.", PrimeraTalla, UltimaTalla);
    }

    public static IEnumerable<Talla> TallasIniciales() =>
        Enumerable.Range(PrimeraTalla, UltimaTalla - PrimeraTalla + 1).Select(numero => new Talla(numero));

    private async Task<bool> SembrarTallasSiFaltanAsync(CancellationToken cancellationToken)
    {
        if (await db.Tallas.AnyAsync(cancellationToken))
        {
            return false;
        }

        db.Tallas.AddRange(TallasIniciales());
        return true;
    }
}
