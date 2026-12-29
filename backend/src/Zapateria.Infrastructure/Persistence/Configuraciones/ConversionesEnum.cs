using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Zapateria.Infrastructure.Persistence.Configuraciones;

internal static class ConversionesEnum
{
    /// <summary>
    /// Guarda un enum como texto en minúsculas ("eu", "hombre"): se lee bien en SQL y no depende del orden del enum.
    /// Cada tabla acompaña la columna con un CHECK que limita los valores.
    /// </summary>
    public static PropertyBuilder<TEnum> ConvertirATextoEnMinusculas<TEnum>(this PropertyBuilder<TEnum> propiedad, int largo)
        where TEnum : struct, Enum =>
        propiedad.HasConversion(new ConvertidorEnumTexto<TEnum>()).HasMaxLength(largo).IsRequired();

    /// <summary>Lo mismo para una columna opcional; EF deja pasar los nulos sin convertirlos.</summary>
    public static PropertyBuilder<TEnum?> ConvertirATextoEnMinusculas<TEnum>(this PropertyBuilder<TEnum?> propiedad, int largo)
        where TEnum : struct, Enum =>
        propiedad.HasConversion(new ConvertidorEnumTexto<TEnum>()).HasMaxLength(largo);

    /// <summary>Valores permitidos para el CHECK de la columna: 'hombre', 'mujer', ...</summary>
    public static string ValoresSql<TEnum>() where TEnum : struct, Enum =>
        string.Join(", ", Enum.GetNames<TEnum>().Select(n => $"'{n.ToLowerInvariant()}'"));

    private sealed class ConvertidorEnumTexto<TEnum>() : ValueConverter<TEnum, string>(
        v => v.ToString().ToLowerInvariant(),
        v => Enum.Parse<TEnum>(v, true))
        where TEnum : struct, Enum;
}
