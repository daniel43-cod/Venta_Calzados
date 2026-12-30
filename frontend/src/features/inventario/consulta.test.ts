import { describe, expect, it } from 'vitest'
import { escribirConsultaInventario, leerConsultaInventario, parametrosInventario, rutaInventario } from './consulta.ts'

describe('parametrosInventario', () => {
  it('con "todos" no envía el estado', () => {
    expect(parametrosInventario({ pagina: 1, busqueda: '', filtro: 'todos' })).toBe('pagina=1&tamanoPagina=20')
  })

  it('envía la búsqueda sin espacios y el estado como lo espera la API', () => {
    expect(parametrosInventario({ pagina: 2, busqueda: ' rx ', filtro: 'bajoMinimo' })).toBe(
      'pagina=2&tamanoPagina=20&busqueda=rx&estado=bajoMinimo',
    )
  })
})

describe('consulta en la dirección', () => {
  it('lo que no se entiende vuelve al valor por defecto', () => {
    expect(leerConsultaInventario(new URLSearchParams('pagina=-3&filtro=raro'))).toEqual({ pagina: 1, busqueda: '', filtro: 'todos' })
  })

  it('ida y vuelta conserva la consulta y omite los valores por defecto', () => {
    const consulta = { pagina: 3, busqueda: 'runner', filtro: 'agotado' } as const
    const parametros = escribirConsultaInventario(consulta)
    expect(parametros.toString()).toBe('pagina=3&busqueda=runner&filtro=agotado')
    expect(leerConsultaInventario(parametros)).toEqual(consulta)
    expect(escribirConsultaInventario({ pagina: 1, busqueda: '', filtro: 'todos' }).toString()).toBe('')
  })
})

describe('rutaInventario', () => {
  it('lleva a Inventario con el filtro y la búsqueda ya puestos', () => {
    expect(rutaInventario('agotado')).toBe('/admin/inventario?filtro=agotado')
    expect(rutaInventario('todos', 'RX-40')).toBe('/admin/inventario?busqueda=RX-40')
    expect(rutaInventario('todos')).toBe('/admin/inventario')
  })
})
