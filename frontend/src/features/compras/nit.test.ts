import { describe, expect, it } from 'vitest'
import { formatearNit, nitValido, normalizarNit } from './nit.ts'

describe('nit', () => {
  it('se limpia de guiones y espacios y queda en mayúsculas', () => {
    expect(normalizarNit(' 576 937-k ')).toBe('576937K')
  })

  it.each(['576937-K', '1234567-9', '123456-0', '576937k'])('acepta %s (verificador correcto)', (nit) => {
    expect(nitValido(nit)).toBe(true)
  })

  it.each(['576937-9', '1234567-8', 'K', '12A456-7', 'CF', '12345678901234'])('rechaza %s', (nit) => {
    expect(nitValido(nit)).toBe(false)
  })

  it('se muestra con el verificador separado por guion', () => {
    expect(formatearNit('576937K')).toBe('576937-K')
  })
})
