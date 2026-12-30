import { describe, expect, it } from 'vitest'
import { fechaCorta, fechaHora, fechaLarga, hoyEnGuatemala, saludo } from './fechas.ts'

// Guatemala está en UTC-6 todo el año: las 14:00 UTC son las 08:00 allá.
describe('saludo', () => {
  it.each([
    ['2026-12-24T06:00:00Z', 'Buenos días'], // 00:00 en Guatemala
    ['2026-12-24T17:59:00Z', 'Buenos días'], // 11:59
    ['2026-12-24T18:00:00Z', 'Buenas tardes'], // 12:00
    ['2026-12-25T00:59:00Z', 'Buenas tardes'], // 18:59
    ['2026-12-25T01:00:00Z', 'Buenas noches'], // 19:00
  ])('a las %s UTC dice "%s"', (instante, esperado) => {
    expect(saludo(new Date(instante))).toBe(esperado)
  })
})

describe('fechaLarga', () => {
  it('usa la fecha de Guatemala aunque en UTC ya sea otro día', () => {
    expect(fechaLarga(new Date('2026-12-25T03:00:00Z'))).toContain('24 de diciembre')
  })
})

describe('fechaHora', () => {
  it('muestra la fecha UTC de la API en hora de Guatemala', () => {
    expect(fechaHora('2026-12-30T03:14:00Z')).toBe('29 dic 2026, 21:14')
  })
})

describe('hoyEnGuatemala', () => {
  it('a las 2 de la mañana UTC todavía es el día anterior en Guatemala', () => {
    expect(hoyEnGuatemala(new Date('2026-12-30T02:00:00Z'))).toBe('2026-12-29')
    expect(hoyEnGuatemala(new Date('2026-12-30T07:00:00Z'))).toBe('2026-12-30')
  })
})

describe('fechaCorta', () => {
  it('muestra la fecha sin correrla un día por la zona horaria', () => {
    expect(fechaCorta('2026-01-01')).toBe('1 ene 2026')
  })
})
