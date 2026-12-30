import { TAMANO_PAGINA } from '../../lib/reglas.ts'
import type { ConsultaCompras, EstadoCompra, FiltroCompra } from './tipos.ts'

const FILTRO_POR_DEFECTO: FiltroCompra = 'vigentes'

export const OPCIONES_FILTRO_COMPRA = [
  { valor: 'vigentes', texto: 'Vigentes' },
  { valor: 'borrador', texto: 'Borradores' },
  { valor: 'confirmada', texto: 'Confirmadas' },
  { valor: 'anulada', texto: 'Anuladas' },
] as const satisfies readonly { valor: FiltroCompra; texto: string }[]

const FILTROS: readonly FiltroCompra[] = OPCIONES_FILTRO_COMPRA.map((o) => o.valor)

/** Parámetros como los espera GET /api/compras; "vigentes" (borradores y confirmadas) no envía el estado. */
export function parametrosCompras({ pagina, busqueda, filtro }: ConsultaCompras): string {
  const p = new URLSearchParams({ pagina: String(pagina), tamanoPagina: String(TAMANO_PAGINA) })
  if (busqueda.trim()) p.set('busqueda', busqueda.trim())
  if (filtro !== 'vigentes') p.set('estado', filtro satisfies EstadoCompra)
  return p.toString()
}

/** Consulta leída de la dirección (?pagina=2&busqueda=c-12&filtro=borrador); lo que no se entiende se ignora. */
export function leerConsultaCompras(parametros: URLSearchParams): ConsultaCompras {
  const pagina = Number(parametros.get('pagina'))
  return {
    pagina: Number.isInteger(pagina) && pagina >= 1 ? pagina : 1,
    busqueda: parametros.get('busqueda') ?? '',
    filtro: FILTROS.find((f) => f === parametros.get('filtro')) ?? FILTRO_POR_DEFECTO,
  }
}

/** Solo lo que no está en su valor por defecto, para que la dirección quede corta. */
export function escribirConsultaCompras({ pagina, busqueda, filtro }: ConsultaCompras): URLSearchParams {
  const p = new URLSearchParams()
  if (pagina > 1) p.set('pagina', String(pagina))
  if (busqueda) p.set('busqueda', busqueda)
  if (filtro !== FILTRO_POR_DEFECTO) p.set('filtro', filtro)
  return p
}
