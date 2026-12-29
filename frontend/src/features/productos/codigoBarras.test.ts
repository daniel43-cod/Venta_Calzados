import { describe, expect, it } from 'vitest'
import { MENSAJE_CODIGO_BARRAS, MENSAJE_EAN13, digitoVerificadorEan13, problemaDeCodigoBarras } from './codigoBarras.ts'

// Mismos casos que CodigoBarrasTests y SolicitudCrearProductoValidatorTests del backend.

describe('digitoVerificadorEan13', () => {
  it('calcula el dígito de un EAN-13 conocido', () => {
    expect(digitoVerificadorEan13('750123456789')).toBe(3)
    expect(digitoVerificadorEan13('400638133393')).toBe(1)
  })
})

describe('problemaDeCodigoBarras', () => {
  it('acepta vacío (es opcional), un EAN-13 correcto y otros largos de fábrica', () => {
    for (const codigo of ['', '   ', '7501234567893', ' 7501234567893 ', '12345678', '12345678901234']) {
      expect(problemaDeCodigoBarras(codigo)).toBeNull()
    }
  })

  it('rechaza letras, espacios en medio y largos fuera de 8 a 14', () => {
    for (const codigo of ['1234567', '123456789012345', '75012345A7893', '7501 234567893']) {
      expect(problemaDeCodigoBarras(codigo)).toBe(MENSAJE_CODIGO_BARRAS)
    }
  })

  it('avisa si un código de 13 dígitos tiene mal el verificador (un error al escribirlo)', () => {
    expect(problemaDeCodigoBarras('7501234567890')).toBe(MENSAJE_EAN13)
  })
})
