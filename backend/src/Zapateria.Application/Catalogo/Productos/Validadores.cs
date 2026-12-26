using FluentValidation;
using Zapateria.Application.Comun;
using Zapateria.Domain.Catalogo;

namespace Zapateria.Application.Catalogo.Productos;

public sealed class ConsultaProductosValidator : ValidadorConsultaPaginada<ConsultaProductos>;

public sealed class SolicitudProductoValidator : AbstractValidator<SolicitudProducto>
{
    public SolicitudProductoValidator()
    {
        RuleFor(s => s.Nombre).TextoObligatorio("el nombre", Producto.NombreLongitudMaxima);
        RuleFor(s => s.Codigo)
            .Must(Producto.CodigoValido)
            .WithMessage($"El código lleva de {Producto.CodigoLongitudMinima} a {Producto.CodigoLongitudMaxima} letras o números, sin espacios (por ejemplo RX).");
        RuleFor(s => s.MarcaId).GreaterThan(0).WithMessage("Elige una marca.");
        RuleFor(s => s.CategoriaId).GreaterThan(0).WithMessage("Elige una categoría.");
        RuleFor(s => s.Genero).IsInEnum().WithMessage("Elige el género.");
        RuleFor(s => s.Descripcion).MaximumLength(Producto.DescripcionLongitudMaxima)
            .WithMessage($"Máximo {Producto.DescripcionLongitudMaxima} caracteres.");
        RuleFor(s => s.PrecioBase).PrecioValido();
        RuleFor(s => s.PesoLb).Must(Producto.PesoValido)
            .WithMessage($"El peso es opcional; si lo escribes, debe ser mayor que cero y hasta {Producto.PesoMaximoLb} lb.");
    }
}

public sealed class SolicitudAgregarVariantesValidator : AbstractValidator<SolicitudAgregarVariantes>
{
    /// <summary>Tope por lote: evita crear cientos de variantes por un clic equivocado.</summary>
    public const int CombinacionesMaximas = 200;

    public SolicitudAgregarVariantesValidator()
    {
        RuleFor(s => s.ColorIds).NotEmpty().WithMessage("Elige al menos un color.");
        RuleFor(s => s.TallaIds).NotEmpty().WithMessage("Elige al menos una talla.");
        RuleFor(s => s)
            .Must(s => s.ColorIds is null || s.TallaIds is null || s.ColorIds.Distinct().Count() * s.TallaIds.Distinct().Count() <= CombinacionesMaximas)
            .WithName("tallaIds")
            .WithMessage($"Máximo {CombinacionesMaximas} variantes por vez.");
        RuleFor(s => s.Precio!.Value).PrecioValido().When(s => s.Precio.HasValue).OverridePropertyName("precio");
        RuleFor(s => s.ExistenciaMinima).ExistenciaMinimaValida();
    }
}

public sealed class SolicitudVarianteValidator : AbstractValidator<SolicitudVariante>
{
    public SolicitudVarianteValidator()
    {
        RuleFor(s => s.Sku).Must(Sku.EsValido)
            .WithMessage($"El SKU lleva hasta {Sku.LongitudMaxima} letras, números, punto o guion, sin espacios.");
        RuleFor(s => s.CodigoBarras)
            .Must(c => CodigoBarras.Normalizar(c) is null || CodigoBarras.EsValido(c))
            .WithMessage($"El código de barras lleva de {CodigoBarras.LongitudMinima} a {CodigoBarras.LongitudMaxima} dígitos, solo números.")
            .Must(c => CodigoBarras.Normalizar(c) is not { Length: CodigoBarras.LongitudEan13 } codigo || CodigoBarras.EsEan13Valido(codigo))
            .WithMessage("El código de 13 dígitos no es un EAN-13 válido; revisa que esté bien escrito.");
        RuleFor(s => s.OrigenCodigoBarras)
            .NotNull().When(s => CodigoBarras.Normalizar(s.CodigoBarras) is not null)
            .WithMessage("Indica de dónde salió el código de barras.")
            .IsInEnum();
        RuleFor(s => s.Precio).PrecioValido();
        RuleFor(s => s.ExistenciaMinima).ExistenciaMinimaValida();
        RuleFor(s => s.LargoPlantillaCm).MedidaValida();
        RuleFor(s => s.AltoCm).MedidaValida();
        RuleFor(s => s.AnchoCm).MedidaValida();
        RuleFor(s => s.DescripcionMedidas).MaximumLength(Medidas.DescripcionLongitudMaxima)
            .WithMessage($"Máximo {Medidas.DescripcionLongitudMaxima} caracteres.");
    }
}

public sealed class SolicitudPrecioVariantesValidator : AbstractValidator<SolicitudPrecioVariantes>
{
    public SolicitudPrecioVariantesValidator()
    {
        RuleFor(s => s.VarianteIds).NotEmpty().WithMessage("Elige al menos una variante.");
        RuleFor(s => s.Precio).PrecioValido();
    }
}

internal static class ReglasVariante
{
    /// <summary>Tope razonable para el aviso de existencia baja de una variante.</summary>
    public const int ExistenciaMinimaMaxima = 10_000;

    public static IRuleBuilderOptions<T, int> ExistenciaMinimaValida<T>(this IRuleBuilder<T, int> regla) =>
        regla.InclusiveBetween(0, ExistenciaMinimaMaxima).WithMessage($"La existencia mínima va de 0 a {ExistenciaMinimaMaxima}.");

    public static IRuleBuilderOptions<T, decimal?> MedidaValida<T>(this IRuleBuilder<T, decimal?> regla) =>
        regla.Must(Medidas.CentimetrosValidos)
            .WithMessage($"La medida es opcional; si la escribes, debe ser mayor que cero y hasta {Medidas.CentimetrosMaximos} cm, con 2 decimales.");
}
