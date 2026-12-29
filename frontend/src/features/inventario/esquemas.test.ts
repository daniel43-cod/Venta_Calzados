import { describe, expect, it } from 'vitest'
import { esquemaAjuste, paresDespues } from './esquemas.ts'

function errores(datos: unknown): Record<string, string> {
  const resultado = esquemaAjuste.safeParse(datos)
  return resultado.success ? {} : Object.fromEntries(resultado.error.issues.map((i) => [i.path.join('.'), i.message]))
}

describe('esquemaAjuste', () => {
  it('acepta un ajuste válido y limpia los espacios del motivo', () => {
    expect(esquemaAjuste.parse({ tipo: 'salida', cantidad: 1, motivo: '  Par dañado ' })).toEqual({
      tipo: 'salida',
      cantidad: 1,
      motivo: 'Par dañado',
    })
  })

  it('exige el motivo', () => {
    expect(errores({ tipo: 'salida', cantidad: 1, motivo: '   ' })).toHaveProperty('motivo')
  })

  it('al sacar o agregar pide al menos 1 par; al contar acepta 0', () => {
    expect(errores({ tipo: 'salida', cantidad: 0, motivo: 'x' })).toEqual({ cantidad: 'Escribe al menos 1 par.' })
    expect(errores({ tipo: 'entrada', cantidad: 0, motivo: 'x' })).toHaveProperty('cantidad')
    expect(errores({ tipo: 'conteo', cantidad: 0, motivo: 'Conteo' })).toEqual({})
  })

  it('rechaza cantidades vacías, con decimales, negativas o enormes', () => {
    for (const cantidad of [Number.NaN, 1.5, -1, 10_000]) {
      expect(errores({ tipo: 'conteo', cantidad, motivo: 'Conteo' })).toHaveProperty('cantidad')
    }
  })
})

describe('paresDespues', () => {
  it('calcula lo que quedará según el tipo de ajuste', () => {
    expect(paresDespues(3, 'salida', 1)).toBe(2)
    expect(paresDespues(3, 'entrada', 2)).toBe(5)
    expect(paresDespues(3, 'conteo', 7)).toBe(7)
    expect(paresDespues(1, 'salida', 2)).toBe(-1)
  })

  it('sin una cantidad válida todavía no calcula', () => {
    expect(paresDespues(3, 'salida', Number.NaN)).toBeNull()
  })
})
