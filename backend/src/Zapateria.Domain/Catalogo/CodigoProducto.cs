using System.Globalization;
using System.Text;

namespace Zapateria.Domain.Catalogo;

/// <summary>
/// Propuesta del código de un producto a partir de su nombre (regla decidida con el dueño): las iniciales de cada
/// palabra, sin tildes y en mayúsculas ("Runner Xtreme" → RX). Con una sola palabra, sus dos primeras letras
/// ("Sandalia" → SA), porque el código lleva mínimo dos. Si ya está en uso se le agrega un número (RX2, RX3…).
/// Es solo una propuesta: quien crea el producto la puede cambiar.
/// </summary>
public static class CodigoProducto
{
    /// <summary>Candidatos que se revisan como máximo; con más productos así, el código se escribe a mano.</summary>
    public const int CandidatosMaximos = 100;

    /// <summary>La base sin número, o null si el nombre no tiene letras ni números.</summary>
    public static string? ProponerBase(string? nombre)
    {
        var palabras = Palabras(nombre);
        if (palabras.Count == 0)
        {
            return null;
        }

        var propuesta = palabras.Count == 1
            ? palabras[0][..Math.Min(Producto.CodigoLongitudMinima, palabras[0].Length)]
            : string.Concat(palabras.Select(p => p[0]));
        return propuesta.Length > Producto.CodigoLongitudMaxima ? propuesta[..Producto.CodigoLongitudMaxima] : propuesta;
    }

    /// <summary>
    /// Códigos en orden de preferencia: la base sola (si ya cumple el largo mínimo) y luego con número (RX2, RX3…).
    /// Si no cabe el número, se recorta la base para no pasar del largo máximo.
    /// </summary>
    public static IReadOnlyList<string> Candidatos(string raiz)
    {
        var candidatos = new List<string>(CandidatosMaximos);
        if (raiz.Length >= Producto.CodigoLongitudMinima)
        {
            candidatos.Add(raiz);
        }

        for (var numero = 2; candidatos.Count < CandidatosMaximos; numero++)
        {
            var sufijo = numero.ToString(CultureInfo.InvariantCulture);
            var largoBase = Math.Min(raiz.Length, Producto.CodigoLongitudMaxima - sufijo.Length);
            candidatos.Add(raiz[..largoBase] + sufijo);
        }

        return candidatos;
    }

    /// <summary>Palabras del nombre en mayúsculas y sin tildes (la Ñ queda como N); todo lo demás las separa.</summary>
    private static List<string> Palabras(string? nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre))
        {
            return [];
        }

        var sinTildes = new StringBuilder(nombre.Length);
        foreach (var caracter in nombre.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(caracter) != UnicodeCategory.NonSpacingMark)
            {
                sinTildes.Append(EsLetraONumero(caracter) ? char.ToUpperInvariant(caracter) : ' ');
            }
        }

        return [.. sinTildes.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries)];
    }

    /// <summary>Solo A-Z y 0-9, lo mismo que acepta el código (letras de otros alfabetos también separan).</summary>
    private static bool EsLetraONumero(char caracter) => char.IsAsciiLetterOrDigit(caracter);
}
