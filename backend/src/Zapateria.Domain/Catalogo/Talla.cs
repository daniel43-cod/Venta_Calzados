using System.Globalization;
using Zapateria.Domain.Common;

namespace Zapateria.Domain.Catalogo;

/// <summary>
/// Talla de calzado: un número entero, el que trae la caja (40, 41…). No hay medias tallas ni sistemas EU/US:
/// lo exacto se anota en las medidas de cada variante (largo de plantilla y descripción).
/// </summary>
public sealed class Talla : Entidad
{
    public const int NumeroMinimo = 1;

    /// <summary>Tope técnico; cubre de sobra las tallas de calzado.</summary>
    public const int NumeroMaximo = 60;

    private Talla()
    {
    }

    public Talla(int numero)
    {
        Numero = numero;
        Activo = true;
    }

    public int Numero { get; private set; }
    public bool Activo { get; private set; }

    /// <summary>Cómo entra en el SKU: RX-NEG-40.</summary>
    public string CodigoParaSku => Numero.ToString(CultureInfo.InvariantCulture);

    public static bool NumeroValido(int numero) => numero is >= NumeroMinimo and <= NumeroMaximo;

    public void CambiarNumero(int numero) => Numero = numero;

    public void Activar() => Activo = true;

    public void Desactivar() => Activo = false;
}
