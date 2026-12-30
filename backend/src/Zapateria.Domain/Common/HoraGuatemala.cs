namespace Zapateria.Domain.Common;

/// <summary>Las fechas se guardan en UTC; lo que el negocio llama "hoy" es el día en Guatemala.</summary>
public static class HoraGuatemala
{
    private static readonly TimeZoneInfo Zona = TimeZoneInfo.FindSystemTimeZoneById("America/Guatemala");

    public static DateOnly Hoy(DateTimeOffset ahora) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(ahora, Zona).DateTime);

    /// <summary>
    /// La próxima vez que en Guatemala den las <paramref name="hora"/>:00 después de <paramref name="ahora"/>
    /// (por ejemplo, la revisión nocturna de las 2:00). Guatemala no cambia de horario en verano.
    /// </summary>
    public static DateTimeOffset ProximaHora(DateTimeOffset ahora, int hora)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(hora);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(hora, 23);

        var local = TimeZoneInfo.ConvertTime(ahora, Zona);
        var candidata = new DateTimeOffset(local.Date.AddHours(hora), local.Offset);
        return (candidata > local ? candidata : candidata.AddDays(1)).ToUniversalTime();
    }
}
