import { describe, expect, it } from 'vitest'
import { cantidadConSigno, resumenExistencias, textoExistencia, textoTallasAgotadas, textoTallasBajoMinimo } from './existencia.ts'
import type { ExistenciaTalla } from './tipos.ts'

function talla(cantidad: number, estado: ExistenciaTalla['estado']): ExistenciaTalla {
  return { varianteId: cantidad, talla: 40, sku: 'RX-40', cantidad, existenciaMinima: 2, estado, activa: true, costoPromedio: null }
}

describe('textoExistencia', () => {
  it('dice los pares, el bajo mínimo o agotado, como en el boceto', () => {
    expect(textoExistencia(talla(4, 'disponible'))).toBe('4 pares')
    expect(textoExistencia(talla(1, 'disponible'))).toBe('1 par')
    expect(textoExistencia(talla(1, 'bajoMinimo'))).toBe('1 · bajo mínimo')
    expect(textoExistencia(talla(0, 'agotado'))).toBe('Agotado')
  })
})

describe('cantidadConSigno', () => {
  it('pone + a lo que entra y − a lo que sale', () => {
    expect(cantidadConSigno(5)).toBe('+5')
    expect(cantidadConSigno(-1)).toBe('−1')
  })
})

describe('resumenExistencias', () => {
  it('suma los pares y cuenta las tallas bajo mínimo y agotadas', () => {
    expect(resumenExistencias([talla(4, 'disponible'), talla(1, 'bajoMinimo'), talla(0, 'agotado')])).toEqual({
      pares: 5,
      bajoMinimo: 1,
      agotadas: 1,
    })
  })
})

describe('totales de la alerta', () => {
  it('concuerdan en singular y plural', () => {
    expect(textoTallasAgotadas(1)).toBe('1 talla agotada')
    expect(textoTallasAgotadas(3)).toBe('3 tallas agotadas')
    expect(textoTallasBajoMinimo(2)).toBe('2 tallas bajo mínimo')
  })
})
