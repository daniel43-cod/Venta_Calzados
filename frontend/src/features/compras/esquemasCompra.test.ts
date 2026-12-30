import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { costoSuperaPrecio, esquemaCompra, esquemaTallasCompra, filasDeTallas, solicitudTallas } from './esquemasCompra.ts'
import type { LineaCompra, TallaParaCompra } from './tipos.ts'

const talla = (varianteId: number, numero: number): TallaParaCompra => ({
  varianteId,
  talla: numero,
  sku: `RX-${numero}`,
  codigoBarras: null,
  precioVenta: 450,
})

const linea = (varianteId: number, cantidad: number, costoUnitario: number): LineaCompra => ({
  varianteId,
  productoId: 1,
  producto: 'Runner X',
  codigo: 'RX',
  talla: 40,
  sku: 'RX-40',
  urlMiniatura: null,
  precioVenta: 450,
  cantidad,
  costoUnitario,
  subtotal: cantidad * costoUnitario,
})

describe('esquemaCompra', () => {
  beforeEach(() => {
    vi.useFakeTimers()
    vi.setSystemTime(new Date('2026-12-29T18:00:00Z'))
  })
  afterEach(() => vi.useRealTimers())

  it('acepta hoy y deja el documento vacío en null', () => {
    const resultado = esquemaCompra.safeParse({ proveedorId: 3, fecha: '2026-12-29', numeroDocumento: '  ' })
    expect(resultado.data).toEqual({ proveedorId: 3, fecha: '2026-12-29', numeroDocumento: null })
  })

  it('rechaza una fecha futura y la falta de proveedor', () => {
    const resultado = esquemaCompra.safeParse({ proveedorId: Number.NaN, fecha: '2026-12-30', numeroDocumento: '' })
    expect(resultado.error?.issues.map((i) => i.path[0]).sort()).toEqual(['fecha', 'proveedorId'])
  })
})

describe('esquemaTallasCompra', () => {
  it('una talla vacía no pide costo; una con pares sí', () => {
    const resultado = esquemaTallasCompra.safeParse({
      tallas: [
        { varianteId: 1, cantidad: '', costo: '' },
        { varianteId: 2, cantidad: '3', costo: '' },
        { varianteId: 3, cantidad: '2', costo: '150.5' },
      ],
    })
    expect(resultado.error?.issues.map((i) => i.path.join('.'))).toEqual(['tallas.1.costo'])
  })

  it('rechaza pares con decimales o de más', () => {
    const resultado = esquemaTallasCompra.safeParse({
      tallas: [
        { varianteId: 1, cantidad: '1.5', costo: '100' },
        { varianteId: 2, cantidad: '10000', costo: '100' },
      ],
    })
    expect(resultado.error?.issues.map((i) => i.path.join('.'))).toEqual(['tallas.0.cantidad', 'tallas.1.cantidad'])
  })
})

describe('tallas de la compra', () => {
  it('llena cada talla con lo que ya lleva la compra', () => {
    expect(filasDeTallas([talla(1, 40), talla(2, 41)], [linea(2, 3, 150)])).toEqual([
      { varianteId: 1, cantidad: '', costo: '' },
      { varianteId: 2, cantidad: '3', costo: '150.00' },
    ])
  })

  it('envía las tallas con pares y en 0 solo las que se vaciaron', () => {
    const filas = [
      { varianteId: 1, cantidad: '2', costo: '120' },
      { varianteId: 2, cantidad: '', costo: '150.00' },
      { varianteId: 3, cantidad: '0', costo: '' },
    ]
    expect(solicitudTallas(filas, [linea(2, 3, 150)])).toEqual([
      { varianteId: 1, cantidad: 2, costoUnitario: 120 },
      { varianteId: 2, cantidad: 0, costoUnitario: 0 },
    ])
  })

  it('avisa cuando el costo pasa del precio de venta', () => {
    expect(costoSuperaPrecio('451', 450)).toBe(true)
    expect(costoSuperaPrecio('450', 450)).toBe(false)
    expect(costoSuperaPrecio('', 450)).toBe(false)
  })
})
