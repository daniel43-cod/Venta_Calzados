import { TAMANO_PAGINA } from './reglas.ts'

/** Una página de un listado (Application/Comun/Paginacion.cs). */
export type Pagina<T> = {
  elementos: T[]
  numeroPagina: number
  tamanoPagina: number
  total: number
  totalPaginas: number
}

/** Filtro de estado de los listados; "todos" no envía el filtro. */
export type FiltroEstado = 'activos' | 'inactivos' | 'todos'

export type ConsultaListado = { pagina: number; busqueda: string; estado: FiltroEstado }

/** Parámetros de la consulta como los espera la API: ?pagina=2&tamanoPagina=20&busqueda=ana&activo=true */
export function parametrosListado({ pagina, busqueda, estado }: ConsultaListado, tamanoPagina = TAMANO_PAGINA): string {
  const p = new URLSearchParams({ pagina: String(pagina), tamanoPagina: String(tamanoPagina) })
  if (busqueda.trim()) p.set('busqueda', busqueda.trim())
  if (estado !== 'todos') p.set('activo', String(estado === 'activos'))
  return p.toString()
}
