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

  it('marca los errores de una lista con la ruta del formulario (tallas[0].x pasa a tallas.0.x)', () => {
    type ConTallas = { tallas: { tallaId: number; existenciaMinima: number }[] }
    const marcar = vi.fn()
    const error = new ErrorApi(400, 'Revisa los datos marcados.', undefined, {
      'tallas[1].existenciaMinima': ['La existencia mínima va de 0 a 10000.'],
      tallas: ['Cada talla va una sola vez.'],
      otro: ['No es de este formulario.'],
    })

    expect(marcarErroresDelServidor<ConTallas>(error, marcar, { campos: ['tallas'] })).toBe(true)
    expect(marcar).toHaveBeenCalledTimes(2)
    expect(marcar).toHaveBeenCalledWith('tallas.1.existenciaMinima', expect.objectContaining({ message: 'La existencia mínima va de 0 a 10000.' }), { shouldFocus: true })
    expect(marcar).toHaveBeenCalledWith('tallas', expect.objectContaining({ message: 'Cada talla va una sola vez.' }), { shouldFocus: false })
  })

  it('si el error no es de ningún campo, deja que se muestre como mensaje general', () => {
    const marcar = vi.fn()
    expect(marcarErroresDelServidor<Datos>(new ErrorApi(403, 'No tienes permiso.'), marcar, { campos: ['telefono'] })).toBe(false)
    expect(marcarErroresDelServidor<Datos>(new Error('otro'), marcar, { campos: ['telefono'] })).toBe(false)
    expect(marcar).not.toHaveBeenCalled()
  })
})
