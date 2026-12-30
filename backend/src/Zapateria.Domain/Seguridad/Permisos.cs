namespace Zapateria.Domain.Seguridad;

/// <summary>Módulos con los que el panel agrupa los permisos.</summary>
public static class ModulosPermiso
{
    public const string Seguridad = "Seguridad";
    public const string Catalogo = "Catálogo";
    public const string Inventario = "Inventario";
    public const string Compras = "Compras";
    public const string Ventas = "Ventas";
    public const string Reportes = "Reportes";
    public const string Pedidos = "Pedidos";
    public const string Reservas = "Reservas";
    public const string Envios = "Envíos";
    public const string Ofertas = "Ofertas";
}

/// <summary>Un permiso del catálogo, tal como se copia a la tabla <c>permisos</c>.</summary>
public sealed record DefinicionPermiso(string Codigo, string Modulo, string Descripcion);

/// <summary>
/// Catálogo fijo de permisos. Solo se agregan programando una función nueva.
/// Al iniciar, la API copia <see cref="Catalogo"/> a la tabla "permisos" para poder listarlos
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
    public const string InventarioVerCostos = "inventario.ver_costos";
    public const string InventarioRevisar = "inventario.revisar";

    public const string ComprasGestionar = "compras.gestionar";
    public const string ComprasAnular = "compras.anular";

    public const string VentasCrear = "ventas.crear";
    public const string VentasVer = "ventas.ver";
    public const string VentasAnular = "ventas.anular";

    public const string ReportesVer = "reportes.ver";

    // Fase 2
    public const string PedidosGestionar = "pedidos.gestionar";
    public const string ReservasCrear = "reservas.crear";
    public const string EnviosGestionar = "envios.gestionar";
    public const string OfertasGestionar = "ofertas.gestionar";

    public static IReadOnlyList<DefinicionPermiso> Catalogo { get; } =
    [
        new(UsuariosGestionar, ModulosPermiso.Seguridad, "Crear, editar, activar y desactivar usuarios, y restablecer sus contraseñas"),
        new(RolesGestionar, ModulosPermiso.Seguridad, "Crear, editar, activar y desactivar roles, y asignarles permisos"),
        new(ProductosVer, ModulosPermiso.Catalogo, "Ver productos, variantes y precios"),
        new(ProductosGestionar, ModulosPermiso.Catalogo, "Crear, editar y publicar productos, y fijar precios"),
        new(InventarioVer, ModulosPermiso.Inventario, "Ver existencias y movimientos de inventario"),
        new(InventarioAjustar, ModulosPermiso.Inventario, "Registrar ajustes de inventario (conteos y mermas)"),
        new(InventarioVerCostos, ModulosPermiso.Inventario, "Ver el costo promedio de cada talla y el costo de cada movimiento"),
        new(InventarioRevisar, ModulosPermiso.Inventario, "Ver la revisión nocturna del inventario (existencias contra movimientos) y pedir una revisión"),
        new(ComprasGestionar, ModulosPermiso.Compras, "Registrar compras a proveedores y gestionar proveedores"),
        new(ComprasAnular, ModulosPermiso.Compras, "Anular compras confirmadas (saca sus pares del inventario)"),
        new(VentasCrear, ModulosPermiso.Ventas, "Registrar ventas en el punto de venta"),
        new(VentasVer, ModulosPermiso.Ventas, "Ver ventas y su detalle"),
        new(VentasAnular, ModulosPermiso.Ventas, "Anular ventas y registrar devoluciones"),
        new(ReportesVer, ModulosPermiso.Reportes, "Ver reportes"),
        new(PedidosGestionar, ModulosPermiso.Pedidos, "Ver pedidos en línea y cambiar su estado"),
        new(ReservasCrear, ModulosPermiso.Reservas, "Crear reservas para recoger en tienda"),
        new(EnviosGestionar, ModulosPermiso.Envios, "Gestionar empresas, zonas y tarifas de envío, y conciliar depósitos"),
        new(OfertasGestionar, ModulosPermiso.Ofertas, "Crear y gestionar ofertas"),
    ];

    public static IReadOnlyList<string> Todos { get; } = Catalogo.Select(p => p.Codigo).ToArray();

    /// <summary>
    /// Permisos que solo puede tener el rol Administrador (el superadministrador los tiene siempre).
    /// Ningún rol normal puede recibirlos: así nadie de nivel normal gestiona usuarios ni se sube de nivel. La revisión del
    /// inventario también es solo de administración: una diferencia la investiga el dueño con el desarrollador.
    /// </summary>
    public static IReadOnlySet<string> ExclusivosDeAdministracion { get; } =
        new HashSet<string>(StringComparer.Ordinal) { UsuariosGestionar, RolesGestionar, InventarioRevisar };

    private static readonly HashSet<string> CodigosValidos = new(Todos, StringComparer.Ordinal);

    public static bool Existe(string codigo) => CodigosValidos.Contains(codigo);
}
