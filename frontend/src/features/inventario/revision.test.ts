import { describe, expect, it } from 'vitest'
import { textoDiferencia, textoQuienYCuando, textoResultado } from './revision.ts'
import type { DiferenciaInventario, RevisionInventario } from './tipos.ts'

const diferencia: DiferenciaInventario = {
  productoId: 1,
  producto: 'Runner X',
  varianteId: 10,
  talla: 40,
  sku: 'RX-40',
  existencia: 4,
  sumaMovimientos: 5,
  ultimaExistenciaDespues: 5,
}

function revision(cambios: Partial<RevisionInventario> = {}): RevisionInventario {
  // 08:00 UTC son las 2:00 en Guatemala.
  return { id: 1, realizadaEn: '2026-12-31T08:00:00Z', automatica: true, realizadaPor: null, tallasRevisadas: 120, diferencias: [], ...cambios }
}

describe('textos de la revisión del inventario', () => {
  it('dice si fue la nocturna o quién la pidió, en hora de Guatemala', () => {
    expect(textoQuienYCuando(revision())).toBe('Revisión automática del 31 dic 2026, 02:00')
    expect(textoQuienYCuando(revision({ automatica: false, realizadaPor: 'Daniel Ceniza' }))).toBe(
      'Revisada por Daniel Ceniza el 31 dic 2026, 02:00',
    )
  })

  it('resume el resultado en singular y plural', () => {
    expect(textoResultado(revision())).toBe('Todo cuadra en 120 tallas.')
    expect(textoResultado(revision({ diferencias: [diferencia] }))).toBe('1 de 120 tallas no cuadra.')
    expect(textoResultado(revision({ diferencias: [diferencia, { ...diferencia, varianteId: 11 }] }))).toBe('2 de 120 tallas no cuadran.')
  })

  it('muestra los tres números que se compararon', () => {
    expect(textoDiferencia(diferencia)).toBe('Guardados 4 · movimientos suman 5 · el último dejó 5')
    expect(textoDiferencia({ ...diferencia, existencia: 2, sumaMovimientos: 0, ultimaExistenciaDespues: null })).toBe(
      'Guardados 2 · movimientos suman 0 · sin movimientos',
    )
  })
})
