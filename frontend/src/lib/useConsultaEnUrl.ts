import { useSearchParams } from 'react-router'
import type { ConsultaListado, FiltroEstado } from './listados.ts'

export const ESTADO_POR_DEFECTO: FiltroEstado = 'activos'
const ESTADOS: readonly FiltroEstado[] = ['activos', 'inactivos', 'todos']

function leerEstado(valor: string | null): FiltroEstado {
  return ESTADOS.find((estado) => estado === valor) ?? ESTADO_POR_DEFECTO
}

function leerPagina(valor: string | null): number {
  const pagina = Number(valor)
  return Number.isInteger(pagina) && pagina >= 1 ? pagina : 1
}

/** Página, búsqueda y estado leídos de la dirección; lo que no se entiende vuelve al valor por defecto. */
export function leerConsultaListado(parametros: URLSearchParams): ConsultaListado {
  return {
    pagina: leerPagina(parametros.get('pagina')),
    busqueda: parametros.get('busqueda') ?? '',
    estado: leerEstado(parametros.get('estado')),
  }
}

/** Escribe solo lo que no está en su valor por defecto, para que la dirección quede corta. */
export function escribirConsultaListado(consulta: ConsultaListado, parametros: URLSearchParams): void {
  if (consulta.pagina > 1) parametros.set('pagina', String(consulta.pagina))
  if (consulta.busqueda) parametros.set('busqueda', consulta.busqueda)
  if (consulta.estado !== ESTADO_POR_DEFECTO) parametros.set('estado', consulta.estado)
}

/**
 * Página, búsqueda y filtro de un listado guardados en la dirección (?pagina=2&busqueda=ana&estado=todos):
 * así sobreviven a una recarga, se pueden compartir y el botón Atrás funciona.
 */
export function useConsultaEnUrl() {
  const [parametros, setParametros] = useSearchParams()

  const consulta = leerConsultaListado(parametros)

  const cambiar = (cambios: Partial<ConsultaListado>) => {
    const nueva = { ...consulta, pagina: 1, ...cambios }
    const p = new URLSearchParams()
    escribirConsultaListado(nueva, p)
    setParametros(p, { replace: true })
  }

  return { consulta, cambiar }
}

export const OPCIONES_ESTADO = [
  { valor: 'activos', texto: 'Activos' },
  { valor: 'inactivos', texto: 'Inactivos' },
  { valor: 'todos', texto: 'Todos' },
] as const satisfies readonly { valor: FiltroEstado; texto: string }[]

/** Para listas de cosas en femenino (marcas, categorías, tallas). */
export const OPCIONES_ESTADO_FEMENINO = [
  { valor: 'activos', texto: 'Activas' },
  { valor: 'inactivos', texto: 'Inactivas' },
  { valor: 'todos', texto: 'Todas' },
] as const satisfies readonly { valor: FiltroEstado; texto: string }[]
