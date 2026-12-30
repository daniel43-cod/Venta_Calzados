import { describe, expect, it } from 'vitest'
import { tallaEscaneada } from './escaneo.ts'
import type { ProductoParaCompra } from './tipos.ts'

const producto: ProductoParaCompra = {
  productoId: 1,
  nombre: 'Runner X',
  codigo: 'RX',
  marca: 'Nike',
  urlMiniatura: null,
  tallas: [
    { varianteId: 10, talla: 40, sku: 'RX-40', codigoBarras: '2000000000107', precioVenta: 450 },
    { varianteId: 11, talla: 41, sku: 'RX-41', codigoBarras: null, precioVenta: 450 },
    { varianteId: 12, talla: 42, sku: 'RX-42', codigoBarras: '4006381333931', precioVenta: 450 },
    { varianteId: 13, talla: 43, sku: 'RX-43', codigoBarras: '4006381333931', precioVenta: 480 },
  ],
}

describe('tallaEscaneada', () => {
  it('encuentra la talla por su código de barras o por su SKU', () => {
    expect(tallaEscaneada([producto], ' 2000000000107 ')?.varianteId).toBe(10)
    expect(tallaEscaneada([producto], 'rx-41')?.varianteId).toBe(11)
  })

  it('un código que comparten varias tallas abre el producto sin elegir talla', () => {
    const encontrada = tallaEscaneada([producto], '4006381333931')
    expect([encontrada?.producto.productoId, encontrada?.varianteId]).toEqual([1, 0])
  })

  it('una búsqueda parcial no elige nada', () => {
    expect(tallaEscaneada([producto], 'RX')).toBeNull()
    expect(tallaEscaneada([producto], '')).toBeNull()
  })
})
