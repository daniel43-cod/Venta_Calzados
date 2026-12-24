import { describe, expect, it, vi } from 'vitest'
import { ErrorApi } from './api.ts'
import { marcarErroresDelServidor } from './formularios.ts'

type Datos = { telefono: string; nombreUsuario: string }

describe('marcarErroresDelServidor', () => {
  it('marca los errores por campo que devuelve la API', () => {
    const marcar = vi.fn()
    const error = new ErrorApi(400, 'Revisa los datos marcados.', undefined, { telefono: ['Debe tener exactamente 8 dígitos, solo números.'] })

    expect(marcarErroresDelServidor<Datos>(error, marcar, { campos: ['telefono', 'nombreUsuario'] })).toBe(true)
    expect(marcar).toHaveBeenCalledWith('telefono', { type: 'server', message: 'Debe tener exactamente 8 dígitos, solo números.' }, { shouldFocus: true })
  })

  it('ubica un error de negocio en su campo por el código', () => {
    const marcar = vi.fn()
    const error = new ErrorApi(409, 'Ese nombre de usuario ya está en uso.', 'usuario.nombre_usuario_en_uso')

    const marcado = marcarErroresDelServidor<Datos>(error, marcar, {
      campos: ['telefono'],
      camposPorCodigo: { 'usuario.nombre_usuario_en_uso': 'nombreUsuario' },
    })

    expect(marcado).toBe(true)
    expect(marcar).toHaveBeenCalledWith('nombreUsuario', expect.objectContaining({ message: 'Ese nombre de usuario ya está en uso.' }), { shouldFocus: true })
  })

  it('si el error no es de ningún campo, deja que se muestre como mensaje general', () => {
    const marcar = vi.fn()
    expect(marcarErroresDelServidor<Datos>(new ErrorApi(403, 'No tienes permiso.'), marcar, { campos: ['telefono'] })).toBe(false)
    expect(marcarErroresDelServidor<Datos>(new Error('otro'), marcar, { campos: ['telefono'] })).toBe(false)
    expect(marcar).not.toHaveBeenCalled()
  })
})
