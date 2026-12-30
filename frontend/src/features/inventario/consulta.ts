import { TAMANO_PAGINA } from '../../lib/reglas.ts'
import type { ConsultaInventario, FiltroExistencia } from './tipos.ts'

const FILTRO_POR_DEFECTO: FiltroExistencia = 'todos'
const FILTROS: readonly FiltroExistencia[] = ['todos', 'bajoMinimo', 'agotado']

export const OPCIONES_FILTRO = [
  { valor: 'todos', texto: 'Todos' },
  { valor: 'bajoMinimo', texto: 'Bajo mínimo' },
  { valor: 'agotado', texto: 'Agotados' },
] as const satisfies readonly { valor: FiltroExistencia; texto: string }[]

/** Parámetros como los espera GET /api/inventario/productos; "todos" no envía el estado. */
export function parametrosInventario({ pagina, busqueda, filtro }: ConsultaInventario): string {
  const p = new URLSearchParams({ pagina: String(pagina), tamanoPagina: String(TAMANO_PAGINA) })
  if (busqueda.trim()) p.set('busqueda', busqueda.trim())
  if (filtro !== 'todos') p.set('estado', filtro)
  return p.toString()
}

/** Consulta leída de la dirección (?pagina=2&busqueda=rx&filtro=agotado); lo que no se entiende se ignora. */
export function leerConsultaInventario(parametros: URLSearchParams): ConsultaInventario {
  const pagina = Number(parametros.get('pagina'))
  return {
    pagina: Number.isInteger(pagina) && pagina >= 1 ? pagina : 1,
    busqueda: parametros.get('busqueda') ?? '',
    filtro: FILTROS.find((f) => f === parametros.get('filtro')) ?? FILTRO_POR_DEFECTO,
  }
}

/** Solo lo que no está en su valor por defecto, para que la dirección quede corta. */
export function escribirConsultaInventario({ pagina, busqueda, filtro }: ConsultaInventario): URLSearchParams {
  const p = new URLSearchParams()
  if (pagina > 1) p.set('pagina', String(pagina))
  if (busqueda) p.set('busqueda', busqueda)
  if (filtro !== FILTRO_POR_DEFECTO) p.set('filtro', filtro)
  return p
}

export const RUTA_INVENTARIO = '/admin/inventario'

/** Dirección de Inventario ya filtrada, para llegar desde otras pantallas (por ejemplo, la alerta del Inicio). */
export function rutaInventario(filtro: FiltroExistencia, busqueda = ''): string {
  const parametros = escribirConsultaInventario({ pagina: 1, busqueda, filtro }).toString()
  return parametros ? `${RUTA_INVENTARIO}?${parametros}` : RUTA_INVENTARIO
}
