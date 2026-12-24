using Zapateria.Domain.Seguridad;

namespace Zapateria.Application.Usuarios;

/// <summary>Roles normales que se crean al instalar el sistema (docs/01-requisitos.md, Roles y permisos).</summary>
public static class RolesIniciales
{
    public static IReadOnlyList<(string Nombre, string Descripcion, string[] Permisos)> Todos { get; } =
    [
        ("Vendedor", "Atiende el punto de venta, los pedidos y las reservas.",
        [
            Permisos.ProductosVer, Permisos.InventarioVer, Permisos.VentasCrear,
            Permisos.VentasVer, Permisos.PedidosGestionar, Permisos.ReservasCrear,
        ]),
        ("Bodeguero", "Registra compras y prepara pedidos.",
        [
            Permisos.ProductosVer, Permisos.InventarioVer, Permisos.ComprasGestionar, Permisos.PedidosGestionar,
        ]),
    ];
}
