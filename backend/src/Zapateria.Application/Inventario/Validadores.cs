using FluentValidation;
using Zapateria.Application.Comun;

namespace Zapateria.Application.Inventario;

public sealed class ConsultaInventarioValidator : ValidadorConsultaPaginada<ConsultaInventario>
{
    public ConsultaInventarioValidator()
    {
        RuleFor(c => c.Estado).IsInEnum().WithMessage("Ese estado no existe.");
    }
}

public sealed class ConsultaMovimientosValidator : ValidadorConsultaPaginada<ConsultaMovimientos>;
