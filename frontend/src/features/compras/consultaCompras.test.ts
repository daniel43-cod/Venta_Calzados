import { describe, expect, it } from 'vitest'
import { escribirConsultaCompras, leerConsultaCompras, parametrosCompras } from './consultaCompras.ts'

describe('consulta de compras', () => {
  it('envía el estado solo si se filtra', () => {
    expect(parametrosCompras({ pagina: 2, busqueda: ' c-12 ', filtro: 'borrador' })).toBe('pagina=2&tamanoPagina=20&busqueda=c-12&estado=borrador')
    expect(parametrosCompras({ pagina: 1, busqueda: '', filtro: 'vigentes' })).toBe('pagina=1&tamanoPagina=20')
  })

  it('ignora lo que no entiende de la dirección', () => {
    expect(leerConsultaCompras(new URLSearchParams('pagina=-3&filtro=perdida'))).toEqual({ pagina: 1, busqueda: '', filtro: 'vigentes' })
    expect(leerConsultaCompras(new URLSearchParams('pagina=2&busqueda=sol&filtro=anulada'))).toEqual({ pagina: 2, busqueda: 'sol', filtro: 'anulada' })
  })

  it('deja la dirección corta con los valores por defecto', () => {
    expect(escribirConsultaCompras({ pagina: 1, busqueda: '', filtro: 'vigentes' }).toString()).toBe('')
    expect(escribirConsultaCompras({ pagina: 3, busqueda: 'fac', filtro: 'confirmada' }).toString()).toBe('pagina=3&busqueda=fac&filtro=confirmada')
  })
})
