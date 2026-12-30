namespace Zapateria.Domain.Compras;

/// <summary>Borrador → Confirmada (suma existencias) → Anulada (las revierte). Un borrador también se puede anular.</summary>
public enum EstadoCompra
{
    Borrador,
    Confirmada,
    Anulada,
}
