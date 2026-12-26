using System.Globalization;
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
    /// <summary>EU: de la 17 (niño) a la 46 (adulto), enteras.</summary>
    private const int PrimeraTallaEu = 17;
    private const int UltimaTallaEu = 46;

    /// <summary>US: de la 5 a la 13, con medias tallas.</summary>
    private const decimal PrimeraTallaUs = 5m;
    private const decimal UltimaTallaUs = 13m;
    private const decimal PasoTallaUs = 0.5m;

    /// <summary>El orden es el valor por 10, así se pueden intercalar medias tallas después (40.5 → 405).</summary>
    private const int FactorOrden = 10;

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

    public static IEnumerable<Talla> TallasIniciales()
    {
        for (var valor = PrimeraTallaEu; valor <= UltimaTallaEu; valor++)
        {
            yield return new Talla(SistemaTalla.Eu, valor.ToString(CultureInfo.InvariantCulture), valor * FactorOrden);
        }

        for (var valor = PrimeraTallaUs; valor <= UltimaTallaUs; valor += PasoTallaUs)
        {
            var texto = valor.ToString("0.#", CultureInfo.InvariantCulture);
            yield return new Talla(SistemaTalla.Us, texto, (int)(valor * FactorOrden));
        }
    }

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
