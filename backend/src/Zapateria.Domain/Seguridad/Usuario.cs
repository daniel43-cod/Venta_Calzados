using Zapateria.Domain.Common;

namespace Zapateria.Domain.Seguridad;

/// <summary>
/// Usuario interno del panel. Inicia sesión con su nombre de usuario y su contraseña. Nunca se borra: se desactiva.
/// El formato de los datos (largos, teléfono, nombre de usuario) lo valida Application antes de llegar aquí;
/// la entidad cuida las reglas de estado.
/// </summary>
public sealed class Usuario : Entidad
{
    public const int NombreLongitudMaxima = 100;
    public const int ApellidoLongitudMaxima = 100;
    public const int ContrasenaLongitudMinima = 8;

    /// <summary>Tope de largo de la contraseña: evita que un texto enorme haga lento el hash.</summary>
    public const int ContrasenaLongitudMaxima = 128;

    private Usuario()
    {
    }

    public string Nombre { get; private set; } = string.Empty;
    public string Apellido { get; private set; } = string.Empty;
    public string Telefono { get; private set; } = string.Empty;

    /// <summary>Con él se inicia sesión. Se guarda en minúsculas.</summary>
    public string NombreUsuario { get; private set; } = string.Empty;

    public string PasswordHash { get; private set; } = string.Empty;
    public long RolId { get; private set; }
    public Rol Rol { get; private set; } = null!;
    public bool Activo { get; private set; }
    public int IntentosFallidos { get; private set; }
    public DateTime? BloqueadoHasta { get; private set; }

    public static Resultado<Usuario> Crear(
        string nombre, string apellido, string telefono, string nombreUsuario, string passwordHash, Rol rol)
    {
        if (!rol.Activo)
        {
            return ErroresSeguridad.RolInactivo;
        }

        var usuario = new Usuario { PasswordHash = passwordHash, Activo = true };
        usuario.ActualizarDatos(nombre, apellido, telefono);
        usuario.CambiarNombreUsuario(nombreUsuario);
        usuario.AsignarRol(rol);
        return usuario;
    }

    /// <summary>Datos que cada quien puede editar de sí mismo.</summary>
    public void ActualizarDatos(string nombre, string apellido, string telefono)
    {
        Nombre = nombre.Trim();
        Apellido = apellido.Trim();
        Telefono = telefono.Trim();
    }

    /// <summary>Solo lo cambia quien gestiona al usuario (ver <see cref="PoliticaJerarquia.PuedeGestionar"/>).</summary>
    public void CambiarNombreUsuario(string nombreUsuario) =>
        NombreUsuario = Common.NombreUsuario.Normalizar(nombreUsuario);

    public Resultado CambiarRol(Rol nuevoRol)
    {
        if (!nuevoRol.Activo)
        {
            return ErroresSeguridad.RolInactivo;
        }

        AsignarRol(nuevoRol);
        return Resultado.Exito();
    }

    /// <summary>Asigna una contraseña nueva (ya con hash) y quita cualquier bloqueo por intentos fallidos.</summary>
    public void EstablecerPasswordHash(string passwordHash)
    {
        PasswordHash = passwordHash;
        DesbloquearIntentos();
    }

    public void Activar() => Activo = true;

    public void Desactivar() => Activo = false;

    /// <summary>Un usuario inactivo, o con el rol inactivo, no puede iniciar sesión.</summary>
    public bool PuedeIniciarSesion() => Activo && Rol.Activo;

    public bool EstaBloqueado(DateTime ahora) => BloqueadoHasta is { } hasta && hasta > ahora;

    public void RegistrarIntentoFallido(DateTime ahora, PoliticaBloqueo politica)
    {
        IntentosFallidos++;
        if (IntentosFallidos >= politica.IntentosMaximos)
        {
            BloqueadoHasta = ahora + politica.Duracion;
            IntentosFallidos = 0;
        }
    }

    public void RegistrarIngresoExitoso() => DesbloquearIntentos();

    private void AsignarRol(Rol rol)
    {
        Rol = rol;
        RolId = rol.Id;
    }

    private void DesbloquearIntentos()
    {
        IntentosFallidos = 0;
        BloqueadoHasta = null;
    }
}
