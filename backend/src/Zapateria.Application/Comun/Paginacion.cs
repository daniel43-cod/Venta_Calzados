using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Zapateria.Application.Comun;

/// <summary>Una página de un listado, con el total para que el panel muestre la paginación.</summary>
public sealed record Pagina<T>(IReadOnlyList<T> Elementos, int NumeroPagina, int TamanoPagina, int Total)
{
    public int TotalPaginas => Total == 0 ? 0 : (int)Math.Ceiling(Total / (double)TamanoPagina);

    /// <summary>La misma página con cada elemento transformado (para lo que no se puede calcular en SQL).</summary>
    public Pagina<TDestino> Mapear<TDestino>(Func<T, TDestino> transformar) =>
        new(Elementos.Select(transformar).ToList(), NumeroPagina, TamanoPagina, Total);
}

/// <summary>Toda consulta de un listado trae página, tamaño y una búsqueda opcional.</summary>
public interface IConsultaPaginada
{
    int Pagina { get; }
    int TamanoPagina { get; }
    string? Busqueda { get; }
}

public static class Paginacion
{
    public const int TamanoPorDefecto = 20;
    public const int TamanoMaximo = 100;
    public const int BusquedaLongitudMaxima = 100;

    /// <summary>Cuenta el total y trae solo la página pedida (dos consultas, ninguna trae filas de más).</summary>
    public static async Task<Pagina<T>> PaginarAsync<T>(
        this IQueryable<T> consulta, IConsultaPaginada pedido, CancellationToken cancellationToken)
    {
        var total = await consulta.CountAsync(cancellationToken);
        var elementos = await consulta
            .Skip((pedido.Pagina - 1) * pedido.TamanoPagina)
            .Take(pedido.TamanoPagina)
            .ToListAsync(cancellationToken);
        return new Pagina<T>(elementos, pedido.Pagina, pedido.TamanoPagina, total);
    }

    /// <summary>Texto de búsqueda listo para comparar: sin espacios a los lados y en minúsculas; nulo si viene vacío.</summary>
    public static string? NormalizarBusqueda(string? busqueda) =>
        string.IsNullOrWhiteSpace(busqueda) ? null : busqueda.Trim().ToLowerInvariant();
}

/// <summary>Reglas comunes de toda consulta paginada; cada listado hereda de aquí.</summary>
public abstract class ValidadorConsultaPaginada<T> : AbstractValidator<T> where T : IConsultaPaginada
{
    protected ValidadorConsultaPaginada()
    {
        RuleFor(c => c.Pagina).GreaterThanOrEqualTo(1).WithMessage("La página empieza en 1.");
        RuleFor(c => c.TamanoPagina).InclusiveBetween(1, Paginacion.TamanoMaximo)
            .WithMessage($"El tamaño de página va de 1 a {Paginacion.TamanoMaximo}.");
        RuleFor(c => c.Busqueda).MaximumLength(Paginacion.BusquedaLongitudMaxima)
            .WithMessage($"La búsqueda admite como máximo {Paginacion.BusquedaLongitudMaxima} caracteres.");
    }
}
