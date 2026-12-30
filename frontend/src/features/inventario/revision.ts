import { fechaHora } from '../../lib/fechas.ts'
import { textoTallas } from './existencia.ts'
import type { DiferenciaInventario, RevisionInventario } from './tipos.ts'

/** "Revisión automática del 31 dic 2026, 02:00" o "Revisada por Daniel Ceniza el 31 dic 2026, 15:20". */
export function textoQuienYCuando(revision: RevisionInventario): string {
  const cuando = fechaHora(revision.realizadaEn)
  return revision.automatica || !revision.realizadaPor
    ? `Revisión automática del ${cuando}`
    : `Revisada por ${revision.realizadaPor} el ${cuando}`
}

/** "Todo cuadra en 120 tallas" o "2 de 120 tallas no cuadran". */
export function textoResultado(revision: RevisionInventario): string {
  const malas = revision.diferencias.length
  if (malas === 0) return `Todo cuadra en ${textoTallas(revision.tallasRevisadas)}.`
  return `${malas} de ${textoTallas(revision.tallasRevisadas)} ${malas === 1 ? 'no cuadra' : 'no cuadran'}.`
}

/** Lo que se comparó en la talla: "Guardados 4 · movimientos suman 5 · el último dejó 5". */
export function textoDiferencia(diferencia: DiferenciaInventario): string {
  const ultimo = diferencia.ultimaExistenciaDespues === null ? 'sin movimientos' : `el último dejó ${diferencia.ultimaExistenciaDespues}`
  return `Guardados ${diferencia.existencia} · movimientos suman ${diferencia.sumaMovimientos} · ${ultimo}`
}
