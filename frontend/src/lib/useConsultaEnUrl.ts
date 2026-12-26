import { useSearchParams } from 'react-router'
import type { ConsultaListado, FiltroEstado } from './listados.ts'

const ESTADO_POR_DEFECTO: FiltroEstado = 'activos'
const ESTADOS: readonly FiltroEstado[] = ['activos', 'inactivos', 'todos']

function leerEstado(valor: string | null): FiltroEstado {
  return ESTADOS.find((estado) => estado === valor) ?? ESTADO_POR_DEFECTO
}

function leerPagina(valor: string | null): number {
  const pagina = Number(valor)
  return Number.isInteger(pagina) && pagina >= 1 ? pagina : 1
}

/**
 * Página, búsqueda y filtro de un listado guardados en la dirección (?pagina=2&busqueda=ana&estado=todos):
 * así sobreviven a una recarga, se pueden compartir y el botón Atrás funciona.
 */
export function useConsultaEnUrl() {
  const [parametros, setParametros] = useSearchParams()

  const consulta: ConsultaListado = {
    pagina: leerPagina(parametros.get('pagina')),
    busqueda: parametros.get('busqueda') ?? '',
    estado: leerEstado(parametros.get('estado')),
  }

  const cambiar = (cambios: Partial<ConsultaListado>) => {
    const nueva = { ...consulta, pagina: 1, ...cambios }
    const p = new URLSearchParams()
    if (nueva.pagina > 1) p.set('pagina', String(nueva.pagina))
    if (nueva.busqueda) p.set('busqueda', nueva.busqueda)
    if (nueva.estado !== ESTADO_POR_DEFECTO) p.set('estado', nueva.estado)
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
