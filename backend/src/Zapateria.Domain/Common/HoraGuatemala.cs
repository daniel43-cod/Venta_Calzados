namespace Zapateria.Domain.Common;

/// <summary>Las fechas se guardan en UTC; lo que el negocio llama "hoy" es el día en Guatemala.</summary>
public static class HoraGuatemala
{
    private static readonly TimeZoneInfo Zona = TimeZoneInfo.FindSystemTimeZoneById("America/Guatemala");

    public static DateOnly Hoy(DateTimeOffset ahora) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(ahora, Zona).DateTime);
}
