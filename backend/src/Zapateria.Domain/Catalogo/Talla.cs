using Zapateria.Domain.Common;

namespace Zapateria.Domain.Catalogo;

/// <summary>
/// Talla en un sistema de numeración (EU o US). El valor es texto porque hay medias tallas y tallas de niño
/// (por ejemplo "7.5" o "13.5C"). El orden define cómo se listan.
/// </summary>
public sealed class Talla : Entidad
{
    public const int ValorLongitudMaxima = 6;

    /// <summary>Letras, números y punto: "40", "7.5", "13.5C". Expresión para el CHECK de la base de datos.</summary>
    public const string PatronValorSql = "^[0-9A-Z.]{1,6}$";

    private const string PrefijoUs = "US";

    private Talla()
    {
    }

    public Talla(SistemaTalla sistema, string valor, int orden)
    {
        Sistema = sistema;
        Actualizar(valor, orden);
        Activo = true;
    }

    public SistemaTalla Sistema { get; private set; }
    public string Valor { get; private set; } = string.Empty;
    public int Orden { get; private set; }
    public bool Activo { get; private set; }

    /// <summary>Cómo se muestra: "40" en EU (el sistema principal de la tienda) y "US 7.5" en US.</summary>
    public string Etiqueta => EtiquetaDe(Sistema, Valor);

    /// <summary>Cómo entra en el SKU: "40" en EU y "US7.5" en US.</summary>
    public string CodigoParaSku => Sistema == SistemaTalla.Eu ? Valor : PrefijoUs + Valor;

    /// <summary>La misma regla, para cuando solo se tienen sistema y valor (por ejemplo, en una consulta proyectada).</summary>
    public static string EtiquetaDe(SistemaTalla sistema, string valor) => sistema == SistemaTalla.Eu ? valor : $"{PrefijoUs} {valor}";

    public void Actualizar(string valor, int orden)
    {
        Valor = NormalizarValor(valor);
        Orden = orden;
    }

    public void Activar() => Activo = true;

    public void Desactivar() => Activo = false;

    public static string NormalizarValor(string valor) => valor.Trim().ToUpperInvariant();

    public static bool ValorValido(string? valor)
    {
        if (valor is null)
        {
            return false;
        }

        var normalizado = NormalizarValor(valor);
        return normalizado.Length is >= 1 and <= ValorLongitudMaxima
            && normalizado.All(c => char.IsAsciiLetterUpper(c) || char.IsAsciiDigit(c) || c == '.');
    }
}
