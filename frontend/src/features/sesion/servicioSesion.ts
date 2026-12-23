import { api, configurarApi } from '../../lib/api.ts'
import { borrarLecturasGuardadas } from '../../lib/cacheLecturas.ts'
import { clienteConsultas } from '../../lib/clienteConsultas.ts'
import { useAlmacenSesion } from './almacenSesion.ts'
import { CLAVE_MI_CUENTA } from './perfil.ts'
import type { RespuestaSesion } from './tipos.ts'

export type DatosInicioSesion = { nombreUsuario: string; contrasena: string }

function guardar(sesion: RespuestaSesion): void {
  clienteConsultas.setQueryData(CLAVE_MI_CUENTA, sesion.perfil)
  useAlmacenSesion.getState().iniciar(sesion.tokenAcceso)
}

function olvidarDatosLocales(): void {
  useAlmacenSesion.getState().terminar()
  clienteConsultas.clear()
}

export async function iniciarSesion(datos: DatosInicioSesion): Promise<void> {
  const sesion = await api<RespuestaSesion>('/autenticacion/inicio-sesion', { metodo: 'POST', cuerpo: datos, sinRenovar: true })
  guardar(sesion)
}

let renovacionEnCurso: Promise<boolean> | null = null

/**
 * Pide un token nuevo con la cookie de renovación. Si varias llamadas reciben 401 a la vez, comparten
 * una sola renovación (la cookie rota en cada uso y un segundo intento con la vieja cerraría la sesión).
 */
export function renovarSesion(): Promise<boolean> {
  renovacionEnCurso ??= api<RespuestaSesion>('/autenticacion/renovacion', { metodo: 'POST', sinRenovar: true })
    .then((sesion) => {
      guardar(sesion)
      return true
    })
    .catch(() => {
      // Sin cookie válida no hay sesión: se vuelve a la pantalla de inicio de sesión.
      olvidarDatosLocales()
      return false
    })
    .finally(() => {
      renovacionEnCurso = null
    })
  return renovacionEnCurso
}

/** Cierra la sesión en el servidor y borra del equipo todo lo consultado, aunque el servidor no responda. */
export async function cerrarSesion(): Promise<void> {
  await api('/autenticacion/cierre-sesion', { metodo: 'POST', sinRenovar: true }).catch(() => undefined)
  olvidarDatosLocales()
  await borrarLecturasGuardadas()
}

/** Se llama una vez al arrancar: el cliente HTTP usa el token de esta sesión y la renueva cuando vence. */
export function conectarSesionConApi(): void {
  configurarApi({
    obtenerToken: () => useAlmacenSesion.getState().token,
    renovarSesion,
  })
}
