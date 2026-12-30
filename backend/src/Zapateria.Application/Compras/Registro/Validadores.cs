using FluentValidation;
using Zapateria.Application.Comun;
using Zapateria.Domain.Common;
using Zapateria.Domain.Compras;

namespace Zapateria.Application.Compras.Registro;

public sealed class ConsultaComprasValidator : ValidadorConsultaPaginada<ConsultaCompras>
{
    public ConsultaComprasValidator()
    {
        RuleFor(c => c.Estado).IsInEnum().WithMessage("Ese estado no existe.");
    }
}

public sealed class ConsultaTallasParaCompraValidator : ValidadorConsultaPaginada<ConsultaTallasParaCompra>;

public sealed class SolicitudCompraValidator : AbstractValidator<SolicitudCompra>
{
    public SolicitudCompraValidator()
    {
        RuleFor(s => s.ProveedorId).GreaterThan(0).WithMessage("Elige el proveedor.");
        RuleFor(s => s.Fecha).NotEqual(default(DateOnly)).WithMessage("Escribe la fecha de la compra.");
        RuleFor(s => s.NumeroDocumento)
            .Must(n => n is null || n.Trim().Length <= Compra.NumeroDocumentoLongitudMaxima)
            .WithMessage($"Máximo {Compra.NumeroDocumentoLongitudMaxima} caracteres.");
    }
}

public sealed class SolicitudTallasCompraValidator : AbstractValidator<SolicitudTallasCompra>
{
    public SolicitudTallasCompraValidator()
    {
        RuleFor(s => s.Tallas)
            .NotEmpty().WithMessage("Indica al menos una talla.")
            .Must(t => t is null || t.Count <= Compra.TallasMaximas).WithMessage($"Máximo {Compra.TallasMaximas} tallas por vez.")
            .Must(t => t is null || t.Select(x => x.VarianteId).Distinct().Count() == t.Count).WithMessage("Cada talla va una sola vez.");
        RuleForEach(s => s.Tallas).ChildRules(talla =>
        {
            talla.RuleFor(t => t.VarianteId).GreaterThan(0).WithMessage("Talla no válida.");
            talla.RuleFor(t => t.Cantidad).InclusiveBetween(0, Compra.CantidadMaximaPorTalla)
                .WithMessage($"Los pares van de 0 (quitar la talla) a {Compra.CantidadMaximaPorTalla}.");
            talla.RuleFor(t => t.CostoUnitario).Must(Dinero.EsPrecioValido).When(t => t.Cantidad > 0)
                .WithMessage("El costo debe ser mayor que cero, con 2 decimales como máximo.");
        });
    }
}
