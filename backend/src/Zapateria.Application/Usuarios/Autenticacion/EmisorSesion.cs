using Microsoft.Extensions.Options;
using Zapateria.Application.Abstracciones;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Application.Usuarios.Autenticacion;

/// <summary>Emite una sesión nueva: token de acceso y token de renovación (guardado solo con su hash). No guarda cambios.</summary>
public sealed class EmisorSesion(IZapateriaDbContext db, IGeneradorTokens generador, IOptions<OpcionesSesion> opciones)
{
    /// <summary>Requiere el usuario con su rol y los permisos del rol cargados.</summary>
    public SesionIniciada Emitir(Usuario usuario, DateTime ahora)
    {
        var valor = generador.GenerarRefresco();
        var token = TokenRefresco.Emitir(
            usuario.Id, generador.CalcularHashRefresco(valor), ahora, TimeSpan.FromDays(opciones.Value.DiasVigenciaRefresco));
        db.TokensRefresco.Add(token);

        return new SesionIniciada(generador.GenerarAcceso(usuario), valor, token.ExpiraEn, PerfilUsuario.Desde(usuario));
    }
}
