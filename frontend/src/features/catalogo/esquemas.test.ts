import { describe, expect, it } from 'vitest'
import { esquemaNombre, esquemaTalla } from './esquemas.ts'

// Mismas reglas que Application/Catalogo/Basicos/Validadores.cs.

describe('esquemaNombre (marcas y categorías)', () => {
  it('quita espacios de los lados y exige el nombre', () => {
    expect(esquemaNombre.parse({ nombre: '  Nike ' })).toEqual({ nombre: 'Nike' })
    expect(esquemaNombre.safeParse({ nombre: '   ' }).success).toBe(false)
  })

  it('acepta hasta 60 caracteres', () => {
    expect(esquemaNombre.safeParse({ nombre: 'a'.repeat(60) }).success).toBe(true)
    expect(esquemaNombre.safeParse({ nombre: 'a'.repeat(61) }).success).toBe(false)
  })
})

describe('esquemaTalla: un número entero, sin medias tallas', () => {
  it.each([1, 17, 40, 46, 60])('acepta la talla %d', (numero) => {
    expect(esquemaTalla.safeParse({ numero }).success).toBe(true)
  })

  it.each([0, -1, 61, 40.5, Number.NaN])('rechaza la talla %d', (numero) => {
    expect(esquemaTalla.safeParse({ numero }).success).toBe(false)
  })

  it('un campo vacío pide escribir la talla', () => {
    const resultado = esquemaTalla.safeParse({ numero: Number.NaN })
    expect(resultado.error?.issues[0]?.message).toBe('Escribe la talla.')
  })
})
