using FluentValidation;
using Zapateria.Application.Comun;
using Zapateria.Domain.Catalogo;

namespace Zapateria.Application.Catalogo.Basicos;

public sealed class ConsultaCatalogoValidator : ValidadorConsultaPaginada<ConsultaCatalogo>;

public sealed class ConsultaTallasValidator : ValidadorConsultaPaginada<ConsultaTallas>
{
    public ConsultaTallasValidator()
    {
        RuleFor(c => c.Sistema).IsInEnum().WithMessage("El sistema de tallas es EU o US.");
    }
}

/// <summary>Nombre de marca o categoría.</summary>
public sealed class SolicitudNombreValidator : AbstractValidator<SolicitudNombre>
{
    public SolicitudNombreValidator()
    {
        RuleFor(s => s.Nombre).TextoObligatorio("el nombre", CatalogoSimple.NombreLongitudMaxima);
    }
}

public sealed class SolicitudColorValidator : AbstractValidator<SolicitudColor>
{
    public SolicitudColorValidator()
    {
        RuleFor(s => s.Nombre).TextoObligatorio("el nombre", Color.NombreLongitudMaxima);
        RuleFor(s => s.Abreviatura)
            .Must(Color.AbreviaturaValida)
            .WithMessage($"La abreviatura lleva de {Color.AbreviaturaLongitudMinima} a {Color.AbreviaturaLongitudMaxima} letras o números, sin espacios (por ejemplo NEG).");
        RuleFor(s => s.Hex)
            .Must(Color.HexValido)
            .WithMessage("El color se escribe como #RRGGBB (por ejemplo #1A1A1A), o se deja vacío.");
    }
}

public sealed class SolicitudTallaValidator : AbstractValidator<SolicitudTalla>
{
    public const int OrdenMaximo = 10_000;

    public SolicitudTallaValidator()
    {
        RuleFor(s => s.Sistema).IsInEnum().WithMessage("El sistema de tallas es EU o US.");
        RuleFor(s => s.Valor)
            .Must(Talla.ValorValido)
            .WithMessage($"La talla lleva de 1 a {Talla.ValorLongitudMaxima} letras, números o punto (por ejemplo 40, 7.5 o 13.5C).");
        RuleFor(s => s.Orden).InclusiveBetween(0, OrdenMaximo).WithMessage($"El orden va de 0 a {OrdenMaximo}.");
    }
}
