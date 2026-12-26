import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '../../lib/api.ts'
import type { Pagina } from '../../lib/listados.ts'
import { parametrosProductos } from './consulta.ts'
import { formularioNuevoProducto, type DatosNuevoProducto } from './esquemas.ts'
import type { CodigoBarrasGenerado, CodigoPropuesto, ConsultaProductos, ProductoCreado, ProductoResumen } from './tipos.ts'

const CLAVE_PRODUCTOS = ['productos'] as const

export function useProductos(consulta: ConsultaProductos) {
  return useQuery({
    queryKey: [...CLAVE_PRODUCTOS, 'lista', consulta],
    queryFn: ({ signal }) => api<Pagina<ProductoResumen>>(`/productos?${parametrosProductos(consulta)}`, { senal: signal }),
    placeholderData: keepPreviousData,
  })
}

/** Crea el producto completo (datos, tallas y foto principal) en una sola llamada multipart. */
export function useCrearProducto() {
  const cliente = useQueryClient()
  return useMutation({
    mutationFn: (datos: DatosNuevoProducto) =>
      api<ProductoCreado>('/productos', { metodo: 'POST', cuerpo: formularioNuevoProducto(datos) }),
    onSuccess: () => cliente.invalidateQueries({ queryKey: CLAVE_PRODUCTOS }),
  })
}

/**
 * Publica o despublica en la tienda en línea. La API exige que esté activo y con al menos una talla activa.
 * Devuelve el producto completo, que aquí no se usa: la lista se vuelve a pedir.
 */
export function useCambiarPublicacion() {
  const cliente = useQueryClient()
  return useMutation({
    mutationFn: ({ id, publicado }: { id: number; publicado: boolean }) =>
      api<unknown>(`/productos/${id}/publicacion`, { metodo: 'PUT', cuerpo: { publicado } }),
    onSuccess: () => cliente.invalidateQueries({ queryKey: CLAVE_PRODUCTOS }),
  })
}

/** Activa o desactiva. Desactivar también lo despublica; activar no lo vuelve a publicar (decisión del dueño). */
export function useCambiarEstadoProducto() {
  const cliente = useQueryClient()
  return useMutation({
    mutationFn: ({ id, activo }: { id: number; activo: boolean }) =>
      api<unknown>(`/productos/${id}/estado`, { metodo: 'PUT', cuerpo: { activo } }),
    onSuccess: () => cliente.invalidateQueries({ queryKey: CLAVE_PRODUCTOS }),
  })
}

/**
 * Código propuesto para el nombre que se está escribiendo (el llamador le pasa el nombre ya retardado).
 * Sin nombre no pregunta. No se guarda en caché: otro producto pudo tomar el código mientras tanto.
 */
export function useCodigoPropuesto(nombre: string) {
  const texto = nombre.trim()
  return useQuery({
    queryKey: [...CLAVE_PRODUCTOS, 'codigo-propuesto', texto],
    queryFn: ({ signal }) =>
      api<CodigoPropuesto>(`/productos/codigo-propuesto?${new URLSearchParams({ nombre: texto })}`, { senal: signal }),
    enabled: texto !== '',
    staleTime: 0,
    gcTime: 0,
  })
}

/** Pide un código de barras interno libre (botón "Generar"). Gasta un número de la secuencia; no se guarda hasta crear el producto. */
export function useGenerarCodigoBarras() {
  return useMutation({
    mutationFn: () => api<CodigoBarrasGenerado>('/productos/codigos-barras-generados', { metodo: 'POST' }),
  })
}
