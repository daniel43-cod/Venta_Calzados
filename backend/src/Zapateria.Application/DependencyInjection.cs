using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Zapateria.Application.Catalogo;
using Zapateria.Application.Catalogo.Basicos;
using Zapateria.Application.Catalogo.Imagenes;
using Zapateria.Application.Catalogo.Productos;
using Zapateria.Application.Compras.Proveedores;
using Zapateria.Application.Compras.Registro;
using Zapateria.Application.Inventario;
using Zapateria.Application.Inventario.Revision;
using Zapateria.Application.Usuarios;
using Zapateria.Application.Usuarios.Autenticacion;
using Zapateria.Application.Usuarios.Gestion;
using Zapateria.Application.Usuarios.Recuperacion;
using Zapateria.Application.Usuarios.Roles;

namespace Zapateria.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);
        services.AddScoped<IInicializadorSeguridad, InicializadorSeguridad>();
        services.AddScoped<IInicializadorCatalogo, InicializadorCatalogo>();
        services.AddScoped<ImagenesProducto>();

        // Catálogo
        services.AddScoped<GestionMarcas>();
        services.AddScoped<GestionCategorias>();
        services.AddScoped<GestionTallas>();
        services.AddScoped<ProductosCompletos>();
        services.AddScoped<ListarProductos>();
        services.AddScoped<ObtenerProducto>();
        services.AddScoped<ProponerCodigoProducto>();
        services.AddScoped<GestionProductos>();
        services.AddScoped<CodigosBarrasInternos>();
        services.AddScoped<VariantesNuevas>();
        services.AddScoped<GestionVariantes>();
        services.AddScoped<GestionImagenesProducto>();

        // Inventario
        services.AddScoped<TransaccionesInventario>();
        services.AddScoped<ExistenciasInventario>();
        services.AddScoped<HistorialMovimientos>();
        services.AddScoped<AlertaExistencias>();
        services.AddScoped<RevisarInventario>();
        services.AddScoped<ConsultaRevisiones>();
        services.AddScoped<RegistrarAjuste>();

        // Compras
        services.AddScoped<GestionProveedores>();
        services.AddScoped<ConsultasCompras>();
        services.AddScoped<TallasParaCompra>();
        services.AddScoped<GestionCompras>();
        services.AddScoped<ConfirmarCompra>();
        services.AddScoped<AnularCompra>();

        // Autenticación y autorización
        services.AddSingleton<CacheActores>();
        services.AddScoped<IServicioActores, ServicioActores>();
        services.AddScoped<EmisorSesion>();
        services.AddScoped<RevocadorSesiones>();
        services.AddScoped<IniciarSesion>();
        services.AddScoped<RenovarSesion>();
        services.AddScoped<CerrarSesion>();
        services.AddScoped<ObtenerMiPerfil>();
        services.AddScoped<CambiarMiContrasena>();

        // Gestión de usuarios
        services.AddScoped<IActorActual, ActorActual>();
        services.AddScoped<VerificadorUnicidad>();
        services.AddScoped<ListarUsuarios>();
        services.AddScoped<ListarRolesAsignables>();
        services.AddScoped<ObtenerUsuario>();
        services.AddScoped<CrearUsuario>();
        services.AddScoped<ActualizarUsuario>();
        services.AddScoped<CambiarEstadoUsuario>();
        services.AddScoped<RestablecerContrasena>();

        // Roles y catálogo de permisos
        services.AddScoped<ListarRoles>();
        services.AddScoped<CrearRol>();
        services.AddScoped<ActualizarRol>();
        services.AddScoped<CambiarEstadoRol>();
        services.AddSingleton<ListarPermisos>();

        // Recuperación del superadmin (solo desde el comando de servidor).
        services.AddScoped<RestablecerSuperadmin>();

        return services;
    }
}
