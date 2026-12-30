import { describe, expect, it } from 'vitest'
import type { VarianteDetalle } from './tipos.ts'
import { codigosDelProducto, resumenTallas, textoMedidas, variantesOrdenadas } from './variantes.ts'

function variante(numero: number, precio: number, activo = true): VarianteDetalle {
  return {
    id: numero,
    talla: { id: numero, numero },
    sku: `RX-${numero}`,
    codigoBarras: null,
    origenCodigoBarras: null,
    precio,
    existenciaMinima: 1,
    medidas: { largoPlantillaCm: null, altoCm: null, anchoCm: null, descripcion: null },
    activo,
  }
}

describe('presentación de las tallas', () => {
  it('ordena de menor a mayor talla', () => {
    expect(variantesOrdenadas([variante(42, 1), variante(38, 1), variante(40, 1)]).map((v) => v.talla.numero)).toEqual([38, 40, 42])
  })

  it('nombra cada medida y omite las que no tiene', () => {
    expect(textoMedidas({ largoPlantillaCm: 25.5, altoCm: 11, anchoCm: null, descripcion: 'angosta' })).toBe('Plantilla 25.5 · Alto 11 cm')
    expect(textoMedidas({ largoPlantillaCm: null, altoCm: null, anchoCm: 9, descripcion: null })).toBe('Ancho 9 cm')
    expect(textoMedidas({ largoPlantillaCm: null, altoCm: null, anchoCm: null, descripcion: 'solo texto' })).toBeNull()
  })

  it('el resumen cuenta activas e inactivas; el rango de precio, solo de las activas', () => {
    expect(resumenTallas([variante(38, 400), variante(40, 450), variante(42, 999, false)])).toEqual({
      activas: 2,
      inactivas: 1,
      precioMinimo: 400,
      precioMaximo: 450,
    })
    expect(resumenTallas([variante(38, 400, false)])).toEqual({ activas: 0, inactivas: 1, precioMinimo: null, precioMaximo: null })
  })
})

describe('codigosDelProducto', () => {
  const conCodigo = (numero: number, codigoBarras: string | null, generado = false): VarianteDetalle => ({
    ...variante(numero, 450),
    codigoBarras,
    origenCodigoBarras: codigoBarras === null ? null : generado ? 'generado' : 'fabricante',
  })

  it('agrupa las tallas que comparten código, sin repetirlo y sin las que no tienen', () => {
    const variantes = [conCodigo(41, '7501234567893'), conCodigo(39, '2000000000015', true), conCodigo(40, '7501234567893'), conCodigo(42, null)]

    expect(codigosDelProducto(variantes)).toEqual([
      { codigo: '2000000000015', tallas: [39], esGenerado: true },
      { codigo: '7501234567893', tallas: [40, 41], esGenerado: false },
    ])
  })
})
