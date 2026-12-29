import { describe, expect, it } from 'vitest'
import { estadoDesdeLista, filtrosParaVolver, idDeProducto } from './rutaDetalle.ts'

describe('idDeProducto', () => {
  it('acepta solo enteros positivos', () => {
    expect(idDeProducto('15')).toBe(15)
    expect(idDeProducto('0')).toBeNull()
    expect(idDeProducto('-3')).toBeNull()
    expect(idDeProducto('1.5')).toBeNull()
    expect(idDeProducto('marcas')).toBeNull()
    expect(idDeProducto(undefined)).toBeNull()
  })

  it('rechaza números que JavaScript no representa exactos', () => {
    expect(idDeProducto('99999999999999999999')).toBeNull()
  })
})

describe('filtrosParaVolver', () => {
  it('devuelve los filtros que pasó la lista', () => {
    expect(filtrosParaVolver(estadoDesdeLista('?pagina=2&marcaId=3'))).toBe('?pagina=2&marcaId=3')
    expect(filtrosParaVolver(estadoDesdeLista(''))).toBe('')
  })

  it('sin estado (enlace directo) o con algo raro, vuelve a la lista sin filtros', () => {
    expect(filtrosParaVolver(null)).toBe('')
    expect(filtrosParaVolver({ filtros: 5 })).toBe('')
    expect(filtrosParaVolver({ filtros: '//otro-sitio.com' })).toBe('')
    expect(filtrosParaVolver({ filtros: '?a=1#x' })).toBe('')
  })
})
