import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '../../lib/api.ts'
import type { Pagina } from '../../lib/listados.ts'
import { TAMANO_PAGINA } from '../../lib/reglas.ts'
import { CLAVE_INVENTARIO } from '../inventario/api.ts'
import { parametrosCompras } from './consultaCompras.ts'
import type { CompraCompleta, CompraResumen, ConsultaCompras, ProductoParaCompra, SolicitudCompra, SolicitudTallaCompra } from './tipos.ts'

/** Todo lo de compras cuelga de esta clave. Todos los endpoints exigen compras.gestionar. */
const CLAVE_COMPRAS = ['compras'] as const
const claveCompra = (id: number) => [...CLAVE_COMPRAS, 'detalle', id] as const

export function useCompras(consulta: ConsultaCompras) {
  return useQuery({
    queryKey: [...CLAVE_COMPRAS, 'lista', consulta],
    queryFn: ({ signal }) => api<Pagina<CompraResumen>>(`/compras?${parametrosCompras(consulta)}`, { senal: signal }),
    placeholderData: keepPreviousData,
  })
}

export function useCompra(id: number) {
  return useQuery({
    queryKey: claveCompra(id),
    queryFn: ({ signal }) => api<CompraCompleta>(`/compras/${id}`, { senal: signal }),
  })
}

/** Productos activos con sus tallas activas que coinciden con la búsqueda (nombre, código, SKU o código de barras). */
export function useProductosParaCompra(busqueda: string, pagina: number) {
  const parametros = new URLSearchParams({ pagina: String(pagina), tamanoPagina: String(TAMANO_PAGINA) })
  if (busqueda.trim()) parametros.set('busqueda', busqueda.trim())
  return useQuery({
    queryKey: [...CLAVE_COMPRAS, 'tallas-disponibles', busqueda.trim(), pagina],
    queryFn: ({ signal }) => api<Pagina<ProductoParaCompra>>(`/compras/tallas-disponibles?${parametros}`, { senal: signal }),
    placeholderData: keepPreviousData,
  })
}

export function useCrearCompra() {
  const guardada = useCompraGuardada()
  return useMutation({
    mutationFn: (solicitud: SolicitudCompra) => api<CompraCompleta>('/compras', { metodo: 'POST', cuerpo: solicitud }),
    onSuccess: guardada,
  })
}

export function useActualizarCompra(id: number) {
  const guardada = useCompraGuardada()
  return useMutation({
    mutationFn: (solicitud: SolicitudCompra) => api<CompraCompleta>(`/compras/${id}`, { metodo: 'PUT', cuerpo: solicitud }),
    onSuccess: guardada,
  })
}

export function useFijarTallasCompra(id: number) {
  const guardada = useCompraGuardada()
  return useMutation({
    mutationFn: (tallas: SolicitudTallaCompra[]) => api<CompraCompleta>(`/compras/${id}/tallas`, { metodo: 'PUT', cuerpo: { tallas } }),
    onSuccess: guardada,
  })
}

/** Confirmar o anular mueve existencias: también se vuelve a pedir el inventario. */
export function useCambiarEstadoCompra(id: number) {
  const guardada = useCompraGuardada()
  const cliente = useQueryClient()
  return useMutation({
    mutationFn: (accion: 'confirmacion' | 'anulacion') => api<CompraCompleta>(`/compras/${id}/${accion}`, { metodo: 'POST' }),
    onSuccess: async (compra) => {
      await guardada(compra)
      await cliente.invalidateQueries({ queryKey: CLAVE_INVENTARIO })
    },
  })
}

/** La respuesta ya es la compra completa: se guarda en su clave y se vuelven a pedir las listas. */
function useCompraGuardada() {
  const cliente = useQueryClient()
  return (compra: CompraCompleta) => {
    cliente.setQueryData(claveCompra(compra.id), compra)
    return cliente.invalidateQueries({ queryKey: [...CLAVE_COMPRAS, 'lista'] })
  }
}
