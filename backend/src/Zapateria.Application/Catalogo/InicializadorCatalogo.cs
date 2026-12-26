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
/// En la primera instalación siembra las tallas y los colores más comunes, para no empezar con el catálogo vacío.
/// Solo actúa si la tabla está vacía: lo que el dueño edite o desactive después no se vuelve a tocar.
/// </summary>
public sealed class InicializadorCatalogo(IZapateriaDbContext db, ILogger<InicializadorCatalogo> logger) : IInicializadorCatalogo
{
    /// <summary>De la 17 (niño) a la 46 (adulto). Las que falten se agregan desde el panel.</summary>
    private const int PrimeraTalla = 17;
    private const int UltimaTalla = 46;

    private static readonly (string Nombre, string Abreviatura, string? Hex)[] ColoresIniciales =
    [
        ("Negro", "NEG", "#1A1A1A"),
        ("Blanco", "BLA", "#FFFFFF"),
        ("Café", "CAF", "#6F4E37"),
        ("Beige", "BEI", "#D8C3A5"),
        ("Gris", "GRI", "#8E8E8E"),
        ("Azul marino", "AZM", "#1F2A44"),
        ("Azul", "AZU", "#2F6DB5"),
        ("Rojo", "ROJ", "#C0392B"),
        ("Rosado", "ROS", "#E8A0B4"),
        ("Verde", "VER", "#2E7D4F"),
        ("Multicolor", "MUL", null),
    ];

    public async Task EjecutarAsync(CancellationToken cancellationToken)
    {
        var sembroTallas = await SembrarTallasSiFaltanAsync(cancellationToken);
        var sembroColores = await SembrarColoresSiFaltanAsync(cancellationToken);
        if (!sembroTallas && !sembroColores)
        {
            return;
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Primera instalación: se sembraron tallas ({Tallas}) y colores ({Colores}).", sembroTallas, sembroColores);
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

    private async Task<bool> SembrarColoresSiFaltanAsync(CancellationToken cancellationToken)
    {
        if (await db.Colores.AnyAsync(cancellationToken))
        {
            return false;
        }

        db.Colores.AddRange(ColoresIniciales.Select(c => new Color(c.Nombre, c.Abreviatura, c.Hex)));
        return true;
    }
}
