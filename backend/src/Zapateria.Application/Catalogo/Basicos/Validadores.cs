using FluentValidation;
using Zapateria.Application.Comun;
using Zapateria.Domain.Catalogo;

namespace Zapateria.Application.Catalogo.Basicos;

public sealed class ConsultaCatalogoValidator : ValidadorConsultaPaginada<ConsultaCatalogo>;

public sealed class ConsultaTallasValidator : ValidadorConsultaPaginada<ConsultaTallas>;

/// <summary>Nombre de marca o categoría.</summary>
public sealed class SolicitudNombreValidator : AbstractValidator<SolicitudNombre>
{
    public SolicitudNombreValidator()
    {
        RuleFor(s => s.Nombre).TextoObligatorio("el nombre", CatalogoSimple.NombreLongitudMaxima);
    }
}

public sealed class SolicitudTallaValidator : AbstractValidator<SolicitudTalla>
{
    public SolicitudTallaValidator()
    {
        RuleFor(s => s.Numero)
            .Must(Talla.NumeroValido)
            .WithMessage($"La talla es un número entero de {Talla.NumeroMinimo} a {Talla.NumeroMaximo}, sin decimales.");
    }
}
