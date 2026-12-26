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
    public SolicitudTallaValidator()
    {
        RuleFor(s => s.Numero)
            .Must(Talla.NumeroValido)
            .WithMessage($"La talla es un número entero de {Talla.NumeroMinimo} a {Talla.NumeroMaximo}, sin decimales.");
    }
}
