import { describe, expect, it } from 'vitest'
import { quetzales, rangoDePrecios } from './dinero.ts'

describe('quetzales', () => {
  it.each([
    [405, 'Q405.00'],
    [180.5, 'Q180.50'],
    [1250, 'Q1,250.00'],
  ])('%d → %s', (monto, esperado) => {
    expect(quetzales(monto)).toBe(esperado)
  })
})

describe('rangoDePrecios', () => {
  it('un solo precio cuando todas las tallas cuestan igual', () => {
    expect(rangoDePrecios(450, 450)).toBe('Q450.00')
  })

  it('el rango cuando unas tallas cuestan más', () => {
    expect(rangoDePrecios(350, 450)).toBe('Q350.00 – Q450.00')
  })

  it('sin tallas activas no hay precio', () => {
    expect(rangoDePrecios(null, null)).toBeNull()
  })
})
