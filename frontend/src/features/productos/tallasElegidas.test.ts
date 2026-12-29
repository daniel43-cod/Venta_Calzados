import { describe, expect, it } from 'vitest'
import { existenciaMinimaEscrita, posicionParaTalla } from './tallasElegidas.ts'

const tallas = [
  { id: 1, numero: 38, activo: true },
  { id: 2, numero: 40, activo: true },
  { id: 3, numero: 42, activo: true },
  { id: 4, numero: 39, activo: true },
]

describe('posicionParaTalla', () => {
  it('pone la talla donde queda ordenada por número', () => {
    const elegidas = [{ tallaId: 1 }, { tallaId: 3 }]
    expect(posicionParaTalla(elegidas, tallas[1], tallas)).toBe(1)
    expect(posicionParaTalla(elegidas, tallas[3], tallas)).toBe(1)
  })

  it('va al final si es la más grande, y al inicio si es la más chica', () => {
    expect(posicionParaTalla([{ tallaId: 1 }, { tallaId: 2 }], tallas[2], tallas)).toBe(2)
    expect(posicionParaTalla([{ tallaId: 2 }], tallas[0], tallas)).toBe(0)
    expect(posicionParaTalla([], tallas[0], tallas)).toBe(0)
  })
})

describe('existenciaMinimaEscrita', () => {
  it('acepta enteros de 0 al máximo', () => {
    expect(existenciaMinimaEscrita('0', 10000)).toBe(0)
    expect(existenciaMinimaEscrita(' 3 ', 10000)).toBe(3)
    expect(existenciaMinimaEscrita('10000', 10000)).toBe(10000)
  })

  it('rechaza vacío, negativos, decimales, letras y lo que pasa del máximo', () => {
    for (const texto of ['', '-1', '2.5', 'dos', '10001']) {
      expect(existenciaMinimaEscrita(texto, 10000)).toBeNull()
    }
  })
})
