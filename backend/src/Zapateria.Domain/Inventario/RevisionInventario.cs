using Zapateria.Domain.Common;

namespace Zapateria.Domain.Inventario;

/// <summary>
/// Lo que encontró la revisión en una talla: sus pares guardados en <c>existencias</c>, lo que suman todos sus
/// movimientos y lo que dejó el último (null si nunca tuvo movimientos).
/// </summary>
public readonly record struct CuadreTalla(long ProductoVarianteId, int Existencia, int SumaMovimientos, int? UltimaExistenciaDespues)
{
    /// <summary>
    /// Cuadra si los pares guardados son la suma de sus movimientos y lo que dejó el último. Sin movimientos, debe
    /// tener 0 pares: la existencia solo cambia mediante movimientos.
    /// </summary>
    public bool Cuadra => Existencia == SumaMovimientos && Existencia == (UltimaExistenciaDespues ?? 0);
}

/// <summary>
/// Una revisión del inventario: compara cada talla con sus movimientos y guarda las que no cuadran. La hace el
/// proceso nocturno (sin usuario) o alguien con <c>inventario.revisar</c>. No corrige nada: una diferencia es un
/// error que hay que investigar.
/// </summary>
public sealed class RevisionInventario : Entidad
{
    private readonly List<DiferenciaInventario> _diferencias = [];

    private RevisionInventario()
    {
    }

    /// <summary>La hizo el proceso nocturno (true) o una persona desde el panel (false).</summary>
    public bool Automatica { get; private set; }

    public int TallasRevisadas { get; private set; }

    public IReadOnlyList<DiferenciaInventario> Diferencias => _diferencias;

    public static RevisionInventario Registrar(IReadOnlyCollection<CuadreTalla> tallas, bool automatica)
    {
        var revision = new RevisionInventario { Automatica = automatica, TallasRevisadas = tallas.Count };
        revision._diferencias.AddRange(tallas.Where(t => !t.Cuadra).Select(t => new DiferenciaInventario(t)));
        return revision;
    }
}

/// <summary>Una talla que no cuadró en una revisión, con los tres números que se compararon.</summary>
public sealed class DiferenciaInventario : Entidad
{
    private DiferenciaInventario()
    {
    }

    internal DiferenciaInventario(CuadreTalla talla)
    {
        ProductoVarianteId = talla.ProductoVarianteId;
        Existencia = talla.Existencia;
        SumaMovimientos = talla.SumaMovimientos;
        UltimaExistenciaDespues = talla.UltimaExistenciaDespues;
    }

    public long RevisionInventarioId { get; private set; }
    public long ProductoVarianteId { get; private set; }
    public int Existencia { get; private set; }
    public int SumaMovimientos { get; private set; }
    public int? UltimaExistenciaDespues { get; private set; }
}
