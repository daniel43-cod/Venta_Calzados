using FluentValidation;
using Zapateria.Application.Comun;
using Zapateria.Domain.Inventario;

namespace Zapateria.Application.Inventario;

public sealed class ConsultaInventarioValidator : ValidadorConsultaPaginada<ConsultaInventario>
{
    public ConsultaInventarioValidator()
    {
        RuleFor(c => c.Estado).IsInEnum().WithMessage("Ese estado no existe.");
    }
}

public sealed class ConsultaMovimientosValidator : ValidadorConsultaPaginada<ConsultaMovimientos>;

public sealed class SolicitudAjusteValidator : AbstractValidator<SolicitudAjuste>
{
    public SolicitudAjusteValidator()
    {
        RuleFor(s => s.Tipo).IsInEnum().WithMessage("Elige si entran, salen o se contaron pares.");
        // Una regla por condición: un When encadenado se aplicaría también a las reglas anteriores de la cadena.
        RuleFor(s => s.Cantidad).GreaterThanOrEqualTo(0).When(s => s.Tipo == TipoAjuste.Conteo)
            .WithMessage("Escribe cuántos pares contaste (0 o más).");
        RuleFor(s => s.Cantidad).GreaterThanOrEqualTo(1).When(s => s.Tipo != TipoAjuste.Conteo)
            .WithMessage("Escribe al menos 1 par.");
        RuleFor(s => s.Cantidad).LessThanOrEqualTo(Existencia.CantidadMaximaPorAjuste).WithMessage($"Máximo {Existencia.CantidadMaximaPorAjuste} pares.");
        RuleFor(s => s.Motivo).TextoObligatorio("el motivo", MovimientoInventario.MotivoLongitudMaxima);
    }
}
