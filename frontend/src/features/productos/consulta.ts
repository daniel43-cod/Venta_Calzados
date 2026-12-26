import { parametrosListado } from '../../lib/listados.ts'
import { escribirConsultaListado, leerConsultaListado } from '../../lib/useConsultaEnUrl.ts'
import { VALORES_GENERO, type ConsultaProductos, type FiltroPublicacion, type Genero } from './tipos.ts'

const PUBLICACION_POR_DEFECTO: FiltroPublicacion = 'todos'
const PUBLICACIONES: readonly FiltroPublicacion[] = ['publicados', 'no_publicados', 'todos']

export const OPCIONES_PUBLICACION = [
  { valor: 'publicados', texto: 'Publicados' },
  { valor: 'no_publicados', texto: 'No publicados' },
  { valor: 'todos', texto: 'Todos' },
] as const satisfies readonly { valor: FiltroPublicacion; texto: string }[]

/** Parámetros como los espera GET /api/productos; los filtros vacíos o en "todos" no se envían. */
export function parametrosProductos(consulta: ConsultaProductos): string {
  const p = new URLSearchParams(parametrosListado(consulta))
  if (consulta.marcaId !== null) p.set('marcaId', String(consulta.marcaId))
  if (consulta.categoriaId !== null) p.set('categoriaId', String(consulta.categoriaId))
  if (consulta.genero !== null) p.set('genero', consulta.genero)
  if (consulta.publicacion !== 'todos') p.set('publicado', String(consulta.publicacion === 'publicados'))
  return p.toString()
}

/** Filtros leídos de la dirección (?marca=3&genero=mujer&publicacion=no_publicados); lo que no se entiende se ignora. */
export function leerConsultaProductos(parametros: URLSearchParams): ConsultaProductos {
  return {
    ...leerConsultaListado(parametros),
    marcaId: leerId(parametros.get('marca')),
    categoriaId: leerId(parametros.get('categoria')),
    genero: VALORES_GENERO.find((g): g is Genero => g === parametros.get('genero')) ?? null,
    publicacion: PUBLICACIONES.find((p) => p === parametros.get('publicacion')) ?? PUBLICACION_POR_DEFECTO,
  }
}

export function escribirConsultaProductos(consulta: ConsultaProductos): URLSearchParams {
  const p = new URLSearchParams()
  escribirConsultaListado(consulta, p)
  if (consulta.marcaId !== null) p.set('marca', String(consulta.marcaId))
  if (consulta.categoriaId !== null) p.set('categoria', String(consulta.categoriaId))
  if (consulta.genero !== null) p.set('genero', consulta.genero)
  if (consulta.publicacion !== PUBLICACION_POR_DEFECTO) p.set('publicacion', consulta.publicacion)
  return p
}

function leerId(valor: string | null): number | null {
  const id = Number(valor)
  return valor !== null && Number.isInteger(id) && id > 0 ? id : null
}
