import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '../../lib/api.ts'
import type { Pagina } from '../../lib/listados.ts'
import { TAMANO_PAGINA } from '../../lib/reglas.ts'
import { parametrosInventario } from './consulta.ts'
import type {
  AjusteRegistrado,
  ConsultaInventario,
  ExistenciasProducto,
  MovimientoResumen,
  EstadoRevisionInventario,
  ResumenExistenciasBajas,
  RevisionInventario,
  SolicitudAjuste,
} from './tipos.ts'

/** Todo lo del inventario cuelga de esta clave: al cambiar un producto o mover existencias se invalida entera. */
export const CLAVE_INVENTARIO = ['inventario'] as const

export function useInventario(consulta: ConsultaInventario) {
  return useQuery({
    queryKey: [...CLAVE_INVENTARIO, 'lista', consulta],
    queryFn: ({ signal }) =>
      api<Pagina<ExistenciasProducto>>(`/inventario/productos?${parametrosInventario(consulta)}`, { senal: signal }),
    placeholderData: keepPreviousData,
  })
}

/** Existencias de un producto para su detalle; solo se piden si el usuario puede ver el inventario. */
export function useExistenciasProducto(productoId: number, habilitado: boolean) {
  return useQuery({
    queryKey: [...CLAVE_INVENTARIO, 'producto', productoId],
    queryFn: ({ signal }) => api<ExistenciasProducto>(`/inventario/productos/${productoId}`, { senal: signal }),
    enabled: habilitado,
  })
}

/** Alerta de existencias bajas del Inicio (la tarjeta solo se muestra a quien puede ver el inventario). */
export function useExistenciasBajas() {
  return useQuery({
    queryKey: [...CLAVE_INVENTARIO, 'existencias-bajas'],
    queryFn: ({ signal }) => api<ResumenExistenciasBajas>('/inventario/existencias-bajas', { senal: signal }),
  })
}

/** Historial de una talla, del más reciente al más antiguo. */
export function useMovimientos(varianteId: number, pagina: number) {
  const parametros = new URLSearchParams({ pagina: String(pagina), tamanoPagina: String(TAMANO_PAGINA) })
  return useQuery({
    queryKey: [...CLAVE_INVENTARIO, 'movimientos', varianteId, pagina],
    queryFn: ({ signal }) =>
      api<Pagina<MovimientoResumen>>(`/inventario/variantes/${varianteId}/movimientos?${parametros}`, { senal: signal }),
    placeholderData: keepPreviousData,
  })
}

/** Ajuste de una talla. Al guardarse cambian la existencia y el historial: se vuelve a pedir todo el inventario. */
export function useRegistrarAjuste(varianteId: number) {
  const cliente = useQueryClient()
  return useMutation({
    mutationFn: (solicitud: SolicitudAjuste) =>
      api<AjusteRegistrado>(`/inventario/variantes/${varianteId}/ajustes`, { metodo: 'POST', cuerpo: solicitud }),
    onSuccess: () => cliente.invalidateQueries({ queryKey: CLAVE_INVENTARIO }),
  })
}

const CLAVE_REVISION = [...CLAVE_INVENTARIO, 'revision'] as const

/** La última revisión del inventario (la tarjeta solo se muestra a quien tiene inventario.revisar). */
export function useRevisionInventario() {
  return useQuery({
    queryKey: CLAVE_REVISION,
    queryFn: ({ signal }) => api<EstadoRevisionInventario>('/inventario/revisiones/ultima', { senal: signal }),
  })
}

/** Revisar ahora, sin esperar a la noche. La respuesta es la nueva última revisión. */
export function useRevisarInventario() {
  const cliente = useQueryClient()
  return useMutation({
    mutationFn: () => api<RevisionInventario>('/inventario/revisiones', { metodo: 'POST' }),
    onSuccess: (revision) => cliente.setQueryData<EstadoRevisionInventario>(CLAVE_REVISION, { ultima: revision }),
  })
}
