import type { EstadoExistencia, ExistenciaTalla, TipoMovimiento } from './tipos.ts'

/** Color de la pastilla, como en el boceto del detalle: verde con pares, ámbar bajo mínimo, rojo agotado. */
export const TONO_EXISTENCIA = {
  disponible: 'exito',
  bajoMinimo: 'alerta',
  agotado: 'peligro',
} as const satisfies Record<EstadoExistencia, string>

export function textoPares(cantidad: number): string {
  return `${cantidad} ${cantidad === 1 ? 'par' : 'pares'}`
}

/** "4 pares", "1 · bajo mínimo" o "Agotado", como en el boceto del detalle. */
export function textoExistencia({ cantidad, estado }: Pick<ExistenciaTalla, 'cantidad' | 'estado'>): string {
  if (estado === 'agotado') return 'Agotado'
  if (estado === 'bajoMinimo') return `${cantidad} · bajo mínimo`
  return textoPares(cantidad)
}

export const TEXTO_TIPO_MOVIMIENTO: Record<TipoMovimiento, string> = {
  compra: 'Compra',
  ajuste: 'Ajuste',
  anulacion: 'Anulación de compra',
}

/** Cantidad con signo: "+5" o "−1" (signo menos tipográfico). */
export function cantidadConSigno(cantidad: number): string {
  return cantidad > 0 ? `+${cantidad}` : `−${Math.abs(cantidad)}`
}

/** Cuadros del detalle: pares en total, tallas bajo mínimo y tallas agotadas. */
export function resumenExistencias(tallas: readonly ExistenciaTalla[]) {
  return {
    pares: tallas.reduce((suma, t) => suma + t.cantidad, 0),
    bajoMinimo: tallas.filter((t) => t.estado === 'bajoMinimo').length,
    agotadas: tallas.filter((t) => t.estado === 'agotado').length,
  }
}

/** "1 talla" o "3 tallas". */
export function textoTallas(cantidad: number): string {
  return `${cantidad} ${cantidad === 1 ? 'talla' : 'tallas'}`
}

/** Totales de la alerta del Inicio: "1 talla agotada", "3 tallas agotadas", "2 tallas bajo mínimo". */
export function textoTallasAgotadas(cantidad: number): string {
  return `${textoTallas(cantidad)} ${cantidad === 1 ? 'agotada' : 'agotadas'}`
}

export function textoTallasBajoMinimo(cantidad: number): string {
  return `${textoTallas(cantidad)} bajo mínimo`
}
