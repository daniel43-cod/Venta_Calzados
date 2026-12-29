import { beforeEach, describe, expect, it, vi } from 'vitest'
import { api, CODIGO_SIN_CONEXION, configurarApi, ErrorApi } from './api.ts'

function respuesta(estado: number, cuerpo?: unknown): Response {
  return new Response(cuerpo === undefined ? null : JSON.stringify(cuerpo), {
    status: estado,
    headers: { 'Content-Type': 'application/problem+json' },
  })
}

async function errorDe(promesa: Promise<unknown>): Promise<ErrorApi> {
  try {
    await promesa
  } catch (error) {
    if (error instanceof ErrorApi) return error
  }
  throw new Error('Se esperaba un ErrorApi')
}

describe('api', () => {
  const fetchFalso = vi.fn<typeof fetch>()
  let token: string | null
  const renovarSesion = vi.fn<() => Promise<boolean>>()

  beforeEach(() => {
    token = 'token-viejo'
    fetchFalso.mockReset()
    renovarSesion.mockReset()
    vi.stubGlobal('fetch', fetchFalso)
    vi.stubGlobal('navigator', { onLine: true })
    configurarApi({ obtenerToken: () => token, renovarSesion })
  })

  it('envía el token de acceso y devuelve el cuerpo', async () => {
    fetchFalso.mockResolvedValueOnce(respuesta(200, { id: 1 }))

    await expect(api('/mi-cuenta')).resolves.toEqual({ id: 1 })
    const [ruta, opciones] = fetchFalso.mock.calls[0]!
    expect(ruta).toBe('/api/mi-cuenta')
    expect(new Headers(opciones?.headers).get('Authorization')).toBe('Bearer token-viejo')
  })

  it('traduce ProblemDetails: mensaje, código y errores por campo', async () => {
    fetchFalso.mockResolvedValueOnce(
      respuesta(409, { detail: 'Ese teléfono ya lo usa otro usuario.', codigo: 'usuario.telefono_en_uso', errors: { telefono: ['x'] } }),
    )

    const error = await errorDe(api('/usuarios', { metodo: 'POST', cuerpo: {} }))

    expect(error).toMatchObject({ estado: 409, message: 'Ese teléfono ya lo usa otro usuario.', codigo: 'usuario.telefono_en_uso' })
    expect(error.errores).toEqual({ telefono: ['x'] })
  })

  it('si la API no manda detalle, usa un mensaje en español según el estado', async () => {
    fetchFalso.mockResolvedValueOnce(respuesta(403, { title: 'Forbidden' }))

    expect((await errorDe(api('/usuarios'))).message).toBe('No tienes permiso para hacer esto.')
  })

  it('con el token vencido renueva una vez y repite la llamada con el token nuevo', async () => {
    fetchFalso.mockResolvedValueOnce(respuesta(401)).mockResolvedValueOnce(respuesta(200, { ok: true }))
    renovarSesion.mockImplementationOnce(() => {
      token = 'token-nuevo'
      return Promise.resolve(true)
    })

    await expect(api('/mi-cuenta')).resolves.toEqual({ ok: true })
    expect(renovarSesion).toHaveBeenCalledTimes(1)
    expect(new Headers(fetchFalso.mock.calls[1]![1]?.headers).get('Authorization')).toBe('Bearer token-nuevo')
  })

  it('si no se puede renovar, responde el 401 sin repetir', async () => {
    fetchFalso.mockResolvedValueOnce(respuesta(401))
    renovarSesion.mockResolvedValueOnce(false)

    expect((await errorDe(api('/mi-cuenta'))).estado).toBe(401)
    expect(fetchFalso).toHaveBeenCalledTimes(1)
  })

  it('las llamadas de sesión no intentan renovar', async () => {
    fetchFalso.mockResolvedValueOnce(respuesta(401))

    await errorDe(api('/autenticacion/renovacion', { metodo: 'POST', sinRenovar: true }))
    expect(renovarSesion).not.toHaveBeenCalled()
  })

  it('sin conexión bloquea toda escritura sin llamar al servidor (PWA de solo lectura)', async () => {
    vi.stubGlobal('navigator', { onLine: false })

    expect((await errorDe(api('/usuarios', { metodo: 'POST', cuerpo: {} }))).codigo).toBe(CODIGO_SIN_CONEXION)
    expect(fetchFalso).not.toHaveBeenCalled()
  })

  it('sin conexión las lecturas sí se intentan (pueden venir de la caché)', async () => {
    vi.stubGlobal('navigator', { onLine: false })
    fetchFalso.mockResolvedValueOnce(respuesta(200, []))

    await expect(api('/usuarios')).resolves.toEqual([])
  })

  it('si el servidor no responde, avisa con un error de red', async () => {
    fetchFalso.mockRejectedValueOnce(new TypeError('Failed to fetch'))

    expect(await errorDe(api('/usuarios'))).toMatchObject({ estado: 0, codigo: 'red.error' })
  })

  it('una respuesta 204 no tiene cuerpo', async () => {
    fetchFalso.mockResolvedValueOnce(new Response(null, { status: 204 }))

    await expect(api('/usuarios/1/contrasena', { metodo: 'PUT', cuerpo: {} })).resolves.toBeUndefined()
  })

  it('envía JSON con su tipo de contenido', async () => {
    fetchFalso.mockResolvedValueOnce(respuesta(200, {}))

    await api('/marcas', { metodo: 'POST', cuerpo: { nombre: 'Nike' } })

    const [, opciones] = fetchFalso.mock.calls[0]!
    expect(new Headers(opciones?.headers).get('Content-Type')).toBe('application/json')
    expect(opciones?.body).toBe('{"nombre":"Nike"}')
  })

  it('un FormData se envía tal cual, sin poner el tipo de contenido (lo pone el navegador con su separador)', async () => {
    fetchFalso.mockResolvedValueOnce(respuesta(201, { id: 7 }))
    const formulario = new FormData()
    formulario.append('nombre', 'Runner')

    await expect(api('/productos', { metodo: 'POST', cuerpo: formulario })).resolves.toEqual({ id: 7 })

    const [, opciones] = fetchFalso.mock.calls[0]!
    expect(opciones?.body).toBe(formulario)
    expect(new Headers(opciones?.headers).has('Content-Type')).toBe(false)
  })
})
