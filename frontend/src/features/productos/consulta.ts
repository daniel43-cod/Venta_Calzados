import { parametrosListado } from '../../lib/listados.ts'
import type { ConsultaProductos } from './tipos.ts'

/** Parámetros como los espera GET /api/productos; los filtros vacíos o en "todos" no se envían. */
export function parametrosProductos(consulta: ConsultaProductos): string {
  const p = new URLSearchParams(parametrosListado(consulta))
  if (consulta.marcaId !== null) p.set('marcaId', String(consulta.marcaId))
  if (consulta.categoriaId !== null) p.set('categoriaId', String(consulta.categoriaId))
  if (consulta.genero !== null) p.set('genero', consulta.genero)
  if (consulta.publicacion !== 'todos') p.set('publicado', String(consulta.publicacion === 'publicados'))
  return p.toString()
}
