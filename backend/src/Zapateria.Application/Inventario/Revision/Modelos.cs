namespace Zapateria.Application.Inventario.Revision;

/// <summary>La última revisión del inventario; null si todavía no se ha hecho ninguna.</summary>
public sealed record EstadoRevisionInventario(RevisionResumen? Ultima);

/// <summary>Una revisión: cuándo y quién (null si fue el proceso nocturno), cuántas tallas revisó y cuáles no cuadraron.</summary>
public sealed record RevisionResumen(
    long Id,
    DateTime RealizadaEn,
    bool Automatica,
    string? RealizadaPor,
    int TallasRevisadas,
    IReadOnlyList<DiferenciaResumen> Diferencias);

/// <summary>Una talla que no cuadró: sus pares guardados, lo que suman sus movimientos y lo que dejó el último.</summary>
public sealed record DiferenciaResumen(
    long ProductoId,
    string Producto,
    long VarianteId,
    int Talla,
    string Sku,
    int Existencia,
    int SumaMovimientos,
    int? UltimaExistenciaDespues);
