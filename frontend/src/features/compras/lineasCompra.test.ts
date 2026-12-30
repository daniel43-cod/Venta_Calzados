import { describe, expect, it } from 'vitest'
import { agruparPorProducto } from './lineasCompra.ts'
import type { LineaCompra } from './tipos.ts'

const linea = (productoId: number, talla: number, cantidad: number, costo: number): LineaCompra => ({
  varianteId: productoId * 100 + talla,
  productoId,
  producto: `Producto ${productoId}`,
  codigo: `P${productoId}`,
  talla,
  sku: `P${productoId}-${talla}`,
  urlMiniatura: null,
  precioVenta: 450,
  cantidad,
  costoUnitario: costo,
  subtotal: cantidad * costo,
})

describe('agruparPorProducto', () => {
  it('junta las tallas de cada producto con sus pares y su subtotal', () => {
    const grupos = agruparPorProducto([linea(1, 40, 1, 0.1), linea(1, 41, 1, 0.2), linea(2, 38, 3, 100)])

    expect(grupos.map((g) => [g.productoId, g.lineas.length, g.pares, g.subtotal])).toEqual([
      [1, 2, 2, 0.3],
      [2, 1, 3, 300],
    ])
  })
})
