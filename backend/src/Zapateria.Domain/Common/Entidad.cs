namespace Zapateria.Domain.Common;

/// <summary>
/// Base de todas las tablas: id y campos de auditoría.
/// Nada se borra físicamente; se desactiva o se anula.
/// </summary>
public abstract class Entidad
{
    public long Id { get; set; }
    public DateTime CreadoEn { get; set; }
    public long? CreadoPor { get; set; }
    public DateTime? ActualizadoEn { get; set; }
    public long? ActualizadoPor { get; set; }
}
