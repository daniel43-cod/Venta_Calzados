namespace Zapateria.Domain.Catalogo;

/// <summary>De dónde salió el código de barras de una variante.</summary>
public enum OrigenCodigoBarras
{
    /// <summary>Se escaneó el que trae la caja.</summary>
    Fabricante,

    /// <summary>Se escribió a mano.</summary>
    Manual,

    /// <summary>Lo generó el sistema (EAN-13 interno con prefijo 2) y se imprime en etiqueta.</summary>
    Generado,
}
