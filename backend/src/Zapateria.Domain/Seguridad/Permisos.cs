namespace Zapateria.Domain.Seguridad;

/// <summary>
/// Catálogo fijo de permisos. Solo se agregan programando una función nueva.
/// Al iniciar, la API los inserta en la tabla "permisos" para poder listarlos
/// y asignarlos a roles desde el panel.
/// </summary>
public static class Permisos
{
    public const string UsuariosGestionar = "usuarios.gestionar";
    public const string RolesGestionar = "roles.gestionar";

    public const string ProductosVer = "productos.ver";
    public const string ProductosGestionar = "productos.gestionar";

    public const string InventarioVer = "inventario.ver";
    public const string InventarioAjustar = "inventario.ajustar";

    public const string ComprasGestionar = "compras.gestionar";

    public const string VentasCrear = "ventas.crear";
    public const string VentasVer = "ventas.ver";
    public const string VentasAnular = "ventas.anular";

    public const string ReportesVer = "reportes.ver";

    // Fase 2
    public const string PedidosGestionar = "pedidos.gestionar";
    public const string ReservasCrear = "reservas.crear";
    public const string EnviosGestionar = "envios.gestionar";
    public const string OfertasGestionar = "ofertas.gestionar";

    public static IReadOnlyList<string> Todos { get; } =
    [
        UsuariosGestionar, RolesGestionar,
        ProductosVer, ProductosGestionar,
        InventarioVer, InventarioAjustar,
        ComprasGestionar,
        VentasCrear, VentasVer, VentasAnular,
        ReportesVer,
        PedidosGestionar, ReservasCrear, EnviosGestionar, OfertasGestionar,
    ];
}
