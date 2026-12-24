using Zapateria.Domain.Common;

namespace Zapateria.Domain.Seguridad;

/// <summary>
/// Rol de usuario. Superadministrador y Administrador son roles de sistema (uno de cada uno);
/// los roles normales se crean desde el panel.
/// </summary>
public sealed class Rol : Entidad
{
    public const int NombreLongitudMaxima = 50;
    public const int DescripcionLongitudMaxima = 250;
    public const string NombreSuperadministrador = "Superadministrador";
    public const string NombreAdministrador = "Administrador";

    private readonly List<RolPermiso> _permisos = [];

    private Rol()
    {
    }

    private Rol(string nombre, string? descripcion, TipoRol tipo)
    {
        Nombre = nombre.Trim();
        Descripcion = NormalizarDescripcion(descripcion);
        Tipo = tipo;
        Activo = true;
    }

    public string Nombre { get; private set; } = string.Empty;
    public string? Descripcion { get; private set; }
    public TipoRol Tipo { get; private set; }
    public bool Activo { get; private set; }
    public IReadOnlyCollection<RolPermiso> Permisos => _permisos;

    public bool EsDeSistema => Tipo != TipoRol.Normal;

    public static Rol CrearNormal(string nombre, string? descripcion) => new(nombre, descripcion, TipoRol.Normal);

    public static Rol CrearSuperadministrador() =>
        new(NombreSuperadministrador, "Dueño de la tienda. Tiene siempre todos los permisos.", TipoRol.Superadmin);

    /// <summary>El rol Administrador nace con todos los permisos del catálogo.</summary>
    public static Rol CrearAdministrador()
    {
        var rol = new Rol(NombreAdministrador, "Gestiona la tienda y a los usuarios de roles normales.", TipoRol.Admin);
        rol.ReemplazarPermisos(Seguridad.Permisos.Todos);
        return rol;
    }

    /// <summary>Permisos que el rol concede de verdad: el superadministrador los tiene todos, siempre.</summary>
    public IReadOnlySet<string> PermisosEfectivos() => CalcularPermisosEfectivos(Tipo, CodigosAsignados());

    /// <summary>La misma regla, para cuando solo se tienen el tipo y los códigos (por ejemplo, en una consulta proyectada).</summary>
    public static IReadOnlySet<string> CalcularPermisosEfectivos(TipoRol tipo, IEnumerable<string> asignados) =>
        new HashSet<string>(tipo == TipoRol.Superadmin ? Seguridad.Permisos.Todos : asignados, StringComparer.Ordinal);

    public Resultado ActualizarDatos(string nombre, string? descripcion)
    {
        if (EsDeSistema)
        {
            return ErroresSeguridad.RolDeSistemaNoEditable;
        }

        Nombre = nombre.Trim();
        Descripcion = NormalizarDescripcion(descripcion);
        return Resultado.Exito();
    }

    public Resultado Activar()
    {
        Activo = true;
        return Resultado.Exito();
    }

    public Resultado Desactivar(bool tieneUsuariosActivos)
    {
        if (EsDeSistema)
        {
            return ErroresSeguridad.RolDeSistemaNoEditable;
        }

        if (tieneUsuariosActivos)
        {
            return ErroresSeguridad.RolConUsuariosActivos;
        }

        Activo = false;
        return Resultado.Exito();
    }

    /// <summary>
    /// Deja al rol exactamente con <paramref name="codigos"/>, validando la jerarquía:
    /// el rol Superadministrador no cambia, el Administrador solo lo cambia el superadmin,
    /// un rol normal no recibe permisos exclusivos de administración y nadie da ni quita permisos que no tiene.
    /// </summary>
    public Resultado AsignarPermisos(IEnumerable<string> codigos, ActorSeguridad actor)
    {
        var solicitados = new HashSet<string>(codigos, StringComparer.Ordinal);

        var error = ValidarQuienCambiaPermisos(actor)
            ?? ValidarPermisosSolicitados(solicitados)
            ?? ValidarCambiosDentroDeLosPermisosDelActor(solicitados, actor);
        if (error is not null)
        {
            return error;
        }

        ReemplazarPermisos(solicitados);
        return Resultado.Exito();
    }

    /// <summary>
    /// Agrega un permiso recién creado en el catálogo. Solo lo usa la sincronización al iniciar,
    /// para que el rol Administrador reciba los permisos nuevos sin recuperar los que el superadmin le quitó.
    /// </summary>
    public void AgregarPermisoNuevoDelCatalogo(string codigo)
    {
        if (Tipo == TipoRol.Admin && !CodigosAsignados().Contains(codigo))
        {
            _permisos.Add(new RolPermiso(codigo));
        }
    }

    private Error? ValidarQuienCambiaPermisos(ActorSeguridad actor) => Tipo switch
    {
        TipoRol.Superadmin => ErroresSeguridad.PermisosDeSuperadminInmutables,
        TipoRol.Admin when actor.Tipo != TipoRol.Superadmin => ErroresSeguridad.SoloSuperadminCambiaPermisosDeAdmin,
        _ when actor.Tipo <= Tipo => ErroresSeguridad.RolFueraDeAlcance,
        _ => null,
    };

    private Error? ValidarPermisosSolicitados(IReadOnlySet<string> solicitados)
    {
        var inexistente = solicitados.FirstOrDefault(codigo => !Seguridad.Permisos.Existe(codigo));
        if (inexistente is not null)
        {
            return ErroresSeguridad.PermisoInexistente(inexistente);
        }

        var recibeExclusivo = Tipo == TipoRol.Normal
            && solicitados.Overlaps(Seguridad.Permisos.ExclusivosDeAdministracion);
        return recibeExclusivo ? ErroresSeguridad.PermisoExclusivoDeAdministracion : null;
    }

    private Error? ValidarCambiosDentroDeLosPermisosDelActor(IReadOnlySet<string> solicitados, ActorSeguridad actor)
    {
        var cambios = new HashSet<string>(solicitados, StringComparer.Ordinal);
        cambios.SymmetricExceptWith(CodigosAsignados());
        return cambios.IsSubsetOf(actor.Permisos) ? null : ErroresSeguridad.PermisoNoPropio;
    }

    private HashSet<string> CodigosAsignados() =>
        new(_permisos.Select(p => p.PermisoCodigo), StringComparer.Ordinal);

    private void ReemplazarPermisos(IEnumerable<string> codigos)
    {
        var deseados = new HashSet<string>(codigos, StringComparer.Ordinal);
        _permisos.RemoveAll(p => !deseados.Contains(p.PermisoCodigo));
        var actuales = CodigosAsignados();
        _permisos.AddRange(deseados.Where(c => !actuales.Contains(c)).Select(c => new RolPermiso(c)));
    }

    private static string? NormalizarDescripcion(string? descripcion) =>
        string.IsNullOrWhiteSpace(descripcion) ? null : descripcion.Trim();
}
