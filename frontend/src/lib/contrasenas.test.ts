import { describe, expect, it } from 'vitest'
import { generarContrasena, LONGITUD_CONTRASENA_GENERADA } from './contrasenas.ts'
import { CONTRASENA_LONGITUD_MINIMA } from './reglas.ts'

const MUESTRAS = 500

describe('generarContrasena', () => {
  const generadas = Array.from({ length: MUESTRAS }, () => generarContrasena())

  it('tiene el largo esperado y supera el mínimo de la API', () => {
    expect(LONGITUD_CONTRASENA_GENERADA).toBeGreaterThan(CONTRASENA_LONGITUD_MINIMA)
    expect(generadas.every((c) => c.length === LONGITUD_CONTRASENA_GENERADA)).toBe(true)
  })

  it('siempre lleva minúscula, mayúscula y dígito', () => {
    expect(generadas.every((c) => /[a-z]/.test(c) && /[A-Z]/.test(c) && /[0-9]/.test(c))).toBe(true)
  })

  it('no usa caracteres que se confunden al dictarlos', () => {
    expect(generadas.some((c) => /[0O1lI]/.test(c))).toBe(false)
  })

  it('no se repite', () => {
    expect(new Set(generadas).size).toBe(MUESTRAS)
  })

  it('respeta un largo distinto', () => {
    expect(generarContrasena(20)).toHaveLength(20)
  })
})
