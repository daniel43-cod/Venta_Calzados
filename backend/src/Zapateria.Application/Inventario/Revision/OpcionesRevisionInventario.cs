namespace Zapateria.Application.Inventario.Revision;

/// <summary>Cuándo corre la revisión nocturna del inventario (sección "RevisionInventario" de la configuración).</summary>
public sealed class OpcionesRevisionInventario
{
    public const string Seccion = "RevisionInventario";

    /// <summary>Apagada en las pruebas automáticas, para que no revise la base de cada prueba al arrancar.</summary>
    public bool Activa { get; init; } = true;

    /// <summary>Hora de Guatemala (0 a 23) a la que corre cada noche: con la tienda cerrada.</summary>
    public int Hora { get; init; } = 2;

    /// <summary>Si al arrancar la última revisión tiene más de esto (o no hay ninguna), se revisa en ese momento.</summary>
    public int HorasMaximasSinRevisar { get; init; } = 24;
}
