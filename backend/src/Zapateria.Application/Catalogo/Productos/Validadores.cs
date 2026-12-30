using FluentValidation;
using Zapateria.Application.Comun;
using Zapateria.Domain.Catalogo;

namespace Zapateria.Application.Catalogo.Productos;

public sealed class ConsultaProductosValidator : ValidadorConsultaPaginada<ConsultaProductos>
{
    public ConsultaProductosValidator()
    {
        RuleFor(c => c.Genero).IsInEnum().WithMessage("Ese género no existe.");
    }
}

/// <summary>Reglas de los datos generales, iguales al crear y al editar.</summary>
public abstract class ValidadorDatosGeneralesProducto<T> : AbstractValidator<T>
    where T : IDatosGeneralesProducto
{
    protected ValidadorDatosGeneralesProducto()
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

public sealed class SolicitudProductoValidator : ValidadorDatosGeneralesProducto<SolicitudProducto>;

public sealed class SolicitudCrearProductoValidator : ValidadorDatosGeneralesProducto<SolicitudCrearProducto>
{
    public SolicitudCrearProductoValidator()
    {
        RuleFor(s => s.Tallas)
            .NotEmpty().WithMessage("Elige al menos una talla.")
            .Must(tallas => tallas is null || tallas.Count <= VariantesNuevas.TallasMaximasPorLote)
            .WithMessage($"Máximo {VariantesNuevas.TallasMaximasPorLote} tallas por vez.")
            .Must(tallas => tallas is null || tallas.DistinctBy(t => t.TallaId).Count() == tallas.Count)
            .WithMessage("Cada talla va una sola vez.");
        RuleForEach(s => s.Tallas).ChildRules(talla =>
        {
            talla.RuleFor(t => t.TallaId).GreaterThan(0).WithMessage("Elige la talla.");
            talla.RuleFor(t => t.ExistenciaMinima).ExistenciaMinimaValida();
            talla.RuleFor(t => t.CodigoBarras).CodigoBarrasValido();
            talla.RuleFor(t => t.OrigenCodigoBarras).IsInEnum();
            talla.RuleFor(t => t.CodigoBarras)
                .Must(CodigoBarras.EsInterno)
                .When(t => t.OrigenCodigoBarras == OrigenCodigoBarras.Generado && CodigoBarras.EsValido(t.CodigoBarras))
                .WithMessage($"Un código generado por el sistema tiene {CodigoBarras.LongitudEan13} dígitos y empieza con {CodigoBarras.PrefijoInterno}.");
        });
    }
}

public sealed class SolicitudAgregarVariantesValidator : AbstractValidator<SolicitudAgregarVariantes>
{
    public SolicitudAgregarVariantesValidator()
    {
        RuleFor(s => s.TallaIds)
            .NotEmpty().WithMessage("Elige al menos una talla.")
            .Must(ids => ids is null || ids.Distinct().Count() <= VariantesNuevas.TallasMaximasPorLote)
            .WithMessage($"Máximo {VariantesNuevas.TallasMaximasPorLote} tallas por vez.");
        RuleFor(s => s.Precio!.Value).PrecioValido().When(s => s.Precio.HasValue).OverridePropertyName("precio");
        RuleFor(s => s.ExistenciaMinima).ExistenciaMinimaValida();
        RuleFor(s => s.CodigoBarras).CodigoBarrasValido();
        RuleFor(s => s.OrigenCodigoBarras).IsInEnum();
        RuleFor(s => s.CodigoBarras)
            .Must(CodigoBarras.EsInterno)
            .When(s => s.OrigenCodigoBarras == OrigenCodigoBarras.Generado && CodigoBarras.EsValido(s.CodigoBarras))
            .WithMessage($"Un código generado por el sistema tiene {CodigoBarras.LongitudEan13} dígitos y empieza con {CodigoBarras.PrefijoInterno}.");
    }
}

public sealed class SolicitudVarianteValidator : AbstractValidator<SolicitudVariante>
{
    public SolicitudVarianteValidator()
    {
        RuleFor(s => s.Sku).Must(Sku.EsValido)
            .WithMessage($"El SKU lleva hasta {Sku.LongitudMaxima} letras, números, punto o guion, sin espacios.");
        RuleFor(s => s.CodigoBarras).CodigoBarrasValido();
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

    /// <summary>Opcional; si viene, solo dígitos de largo razonable, y si tiene 13, con su dígito verificador bien.</summary>
    public static IRuleBuilderOptions<T, string?> CodigoBarrasValido<T>(this IRuleBuilder<T, string?> regla) =>
        regla
            .Must(c => CodigoBarras.Normalizar(c) is null || CodigoBarras.EsValido(c))
            .WithMessage($"El código de barras lleva de {CodigoBarras.LongitudMinima} a {CodigoBarras.LongitudMaxima} dígitos, solo números.")
            .Must(c => CodigoBarras.Normalizar(c) is not { Length: CodigoBarras.LongitudEan13 } codigo || CodigoBarras.EsEan13Valido(codigo))
            .WithMessage("El código de 13 dígitos no es un EAN-13 válido; revisa que esté bien escrito.");

    public static IRuleBuilderOptions<T, decimal?> MedidaValida<T>(this IRuleBuilder<T, decimal?> regla) =>
        regla.Must(Medidas.CentimetrosValidos)
            .WithMessage($"La medida es opcional; si la escribes, debe ser mayor que cero y hasta {Medidas.CentimetrosMaximos} cm, con 2 decimales.");
}

public sealed class ConsultaCodigoPropuestoValidator : AbstractValidator<ConsultaCodigoPropuesto>
{
    public ConsultaCodigoPropuestoValidator()
    {
        RuleFor(c => c.Nombre).MaximumLength(Producto.NombreLongitudMaxima)
            .WithMessage($"Máximo {Producto.NombreLongitudMaxima} caracteres.");
    }
}
