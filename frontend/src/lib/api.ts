import { z } from 'zod'

/** Errores por campo que devuelve la API (claves en camelCase, igual que los campos del formulario). */
export type ErroresDeCampo = Record<string, string[]>

/** Error de la API ya traducido desde ProblemDetails (RFC 9457). */
export class ErrorApi extends Error {
  readonly estado: number
  readonly codigo: string | undefined
  readonly errores: ErroresDeCampo

  constructor(estado: number, mensaje: string, codigo?: string, errores: ErroresDeCampo = {}) {
    super(mensaje)
    this.name = 'ErrorApi'
    this.estado = estado
    this.codigo = codigo
    this.errores = errores
  }
}

export const CODIGO_SIN_CONEXION = 'red.sin_conexion'
const CODIGO_ERROR_DE_RED = 'red.error'

const MENSAJES_POR_ESTADO: Record<number, string> = {
  400: 'Revisa los datos marcados.',
  401: 'Tu sesión terminó. Inicia sesión de nuevo.',
  403: 'No tienes permiso para hacer esto.',
  404: 'No se encontró lo que buscas.',
  409: 'La operación choca con datos que ya existen.',
  429: 'Hiciste demasiados intentos seguidos. Espera un minuto e intenta de nuevo.',
}
const MENSAJE_GENERICO = 'Ocurrió un error inesperado. Intenta de nuevo.'

const esquemaProblema = z.object({
  detail: z.string().optional(),
  codigo: z.string().optional(),
  errors: z.record(z.string(), z.array(z.string())).optional(),
})

type Metodo = 'GET' | 'POST' | 'PUT' | 'DELETE'

export type OpcionesApi = {
  metodo?: Metodo
  /** JSON, o FormData para subir archivos (multipart). */
  cuerpo?: unknown
  senal?: AbortSignal
  /** Para las llamadas de sesión: un 401 no dispara otra renovación. */
  sinRenovar?: boolean
}

type ConfiguracionApi = {
  obtenerToken: () => string | null
  /** Intenta renovar la sesión con la cookie; devuelve si lo logró. */
  renovarSesion: () => Promise<boolean>
}

let configuracion: ConfiguracionApi = {
  obtenerToken: () => null,
  renovarSesion: () => Promise.resolve(false),
}

/** La sesión se conecta aquí al arrancar; así este módulo no depende de ella. */
export function configurarApi(nueva: ConfiguracionApi): void {
  configuracion = nueva
}

/**
 * Llama a la API (Vite redirige /api al backend en desarrollo). Pone el token de acceso; si vence,
 * renueva la sesión una vez y repite la llamada. Sin internet bloquea toda escritura: la PWA es de solo lectura.
 */
export async function api<T>(ruta: string, opciones: OpcionesApi = {}): Promise<T> {
  const metodo = opciones.metodo ?? 'GET'
  if (metodo !== 'GET' && !navigator.onLine) {
    throw new ErrorApi(0, 'Sin conexión: puedes consultar, pero no guardar cambios.', CODIGO_SIN_CONEXION)
  }

  let respuesta = await enviar(ruta, metodo, opciones)
  if (respuesta.status === 401 && !opciones.sinRenovar && (await configuracion.renovarSesion())) {
    respuesta = await enviar(ruta, metodo, opciones)
  }

  if (!respuesta.ok) {
    throw await leerError(respuesta)
  }

  return (respuesta.status === 204 ? undefined : await respuesta.json()) as T
}

async function enviar(ruta: string, metodo: Metodo, opciones: OpcionesApi): Promise<Response> {
  const encabezados: Record<string, string> = { Accept: 'application/json' }
  const token = configuracion.obtenerToken()
  if (token) {
    encabezados.Authorization = `Bearer ${token}`
  }
  const esFormulario = opciones.cuerpo instanceof FormData
  // Con FormData el navegador pone multipart/form-data con su separador; escribirlo a mano lo rompería.
  if (opciones.cuerpo !== undefined && !esFormulario) {
    encabezados['Content-Type'] = 'application/json'
  }

  try {
    return await fetch(`/api${ruta}`, {
      method: metodo,
      headers: encabezados,
      body: cuerpoDeLaPeticion(opciones.cuerpo),
      credentials: 'same-origin',
      signal: opciones.senal,
    })
  } catch (error) {
    if (error instanceof DOMException && error.name === 'AbortError') {
      throw error
    }
    throw new ErrorApi(0, 'No se pudo conectar con el servidor. Revisa tu conexión e intenta de nuevo.', CODIGO_ERROR_DE_RED)
  }
}

function cuerpoDeLaPeticion(cuerpo: unknown): BodyInit | undefined {
  if (cuerpo === undefined) return undefined
  return cuerpo instanceof FormData ? cuerpo : JSON.stringify(cuerpo)
}

async function leerError(respuesta: Response): Promise<ErrorApi> {
  const cuerpo: unknown = await respuesta.json().catch(() => null)
  const problema = esquemaProblema.safeParse(cuerpo)
  const datos = problema.success ? problema.data : {}
  const mensaje = datos.detail ?? MENSAJES_POR_ESTADO[respuesta.status] ?? MENSAJE_GENERICO
  return new ErrorApi(respuesta.status, mensaje, datos.codigo, datos.errors)
}

/** Mensaje para mostrar de cualquier error capturado. */
export function mensajeDeError(error: unknown): string {
  return error instanceof ErrorApi ? error.message : MENSAJE_GENERICO
}
