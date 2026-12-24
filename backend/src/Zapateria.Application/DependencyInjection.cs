using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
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
