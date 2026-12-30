import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '../../lib/api.ts'
import { CLAVE_INVENTARIO } from '../inventario/api.ts'
import type { Pagina } from '../../lib/listados.ts'
import { parametrosProductos } from './consulta.ts'
import { formularioNuevoProducto, type DatosNuevoProducto } from './esquemas.ts'
import type {
  CodigoBarrasGenerado,
  CodigoPropuesto,
  ConsultaProductos,
  ProductoCreado,
  ProductoDetalle,
  ProductoResumen,
  SolicitudAgregarVariantes,
  SolicitudPrecioVariantes,
  SolicitudProducto,
  SolicitudVariante,
} from './tipos.ts'

const CLAVE_PRODUCTOS = ['productos'] as const
const CLAVE_LISTAS = [...CLAVE_PRODUCTOS, 'lista'] as const
const claveDetalle = (id: number) => [...CLAVE_PRODUCTOS, 'detalle', id] as const

export function useProductos(consulta: ConsultaProductos) {
  return useQuery({
    queryKey: [...CLAVE_LISTAS, consulta],
    queryFn: ({ signal }) => api<Pagina<ProductoResumen>>(`/productos?${parametrosProductos(consulta)}`, { senal: signal }),
    placeholderData: keepPreviousData,
  })
}

/** El producto completo para la pantalla de detalle. Las URLs de las fotos vencen: se piden de nuevo con él. */
export function useProducto(id: number) {
  return useQuery({
    queryKey: claveDetalle(id),
    queryFn: ({ signal }) => api<ProductoDetalle>(`/productos/${id}`, { senal: signal }),
  })
}

/** Crea el producto completo (datos, tallas y foto principal) en una sola llamada multipart. */
export function useCrearProducto() {
  const cliente = useQueryClient()
  return useMutation({
    mutationFn: (datos: DatosNuevoProducto) =>
      api<ProductoCreado>('/productos', { metodo: 'POST', cuerpo: formularioNuevoProducto(datos) }),
    onSuccess: () => cliente.invalidateQueries({ queryKey: CLAVE_LISTAS }),
  })
}

/**
 * Todo cambio a un producto responde con el producto completo: se guarda como su detalle (sin pedirlo otra vez)
 * y las listas se vuelven a pedir cuando se muestren.
 */
function useCambioProducto<V>(llamar: (variables: V) => Promise<ProductoDetalle>) {
  const cliente = useQueryClient()
  return useMutation({
    mutationFn: llamar,
    onSuccess: (producto) => {
      cliente.setQueryData(claveDetalle(producto.id), producto)
      // Tallas nuevas, activadas o desactivadas cambian lo que muestra el inventario.
      return Promise.all([cliente.invalidateQueries({ queryKey: CLAVE_LISTAS }), cliente.invalidateQueries({ queryKey: CLAVE_INVENTARIO })])
    },
  })
}

/** Publica o despublica en la tienda en línea. La API exige que esté activo y con al menos una talla activa. */
export function useCambiarPublicacion() {
  return useCambioProducto(({ id, publicado }: { id: number; publicado: boolean }) =>
    api<ProductoDetalle>(`/productos/${id}/publicacion`, { metodo: 'PUT', cuerpo: { publicado } }),
  )
}

/** Activa o desactiva. Desactivar también lo despublica; activar no lo vuelve a publicar (decisión del dueño). */
export function useCambiarEstadoProducto() {
  return useCambioProducto(({ id, activo }: { id: number; activo: boolean }) =>
    api<ProductoDetalle>(`/productos/${id}/estado`, { metodo: 'PUT', cuerpo: { activo } }),
  )
}

/** Datos generales. Cambiar el código no cambia los SKU que ya existen (decisión del dueño). */
export function useActualizarProducto(id: number) {
  return useCambioProducto((solicitud: SolicitudProducto) =>
    api<ProductoDetalle>(`/productos/${id}`, { metodo: 'PUT', cuerpo: solicitud }),
  )
}

export function useAgregarImagen(id: number) {
  return useCambioProducto((archivo: File) => {
    const formulario = new FormData()
    formulario.append('imagen', archivo, archivo.name)
    return api<ProductoDetalle>(`/productos/${id}/imagenes`, { metodo: 'POST', cuerpo: formulario })
  })
}

export function useMarcarImagenPrincipal(id: number) {
  return useCambioProducto((imagenId: number) =>
    api<ProductoDetalle>(`/productos/${id}/imagenes/${imagenId}/principal`, { metodo: 'PUT' }),
  )
}

/** Quita la foto (nunca la última). La API conserva el registro desactivado. */
export function useQuitarImagen(id: number) {
  return useCambioProducto((imagenId: number) => api<ProductoDetalle>(`/productos/${id}/imagenes/${imagenId}`, { metodo: 'DELETE' }))
}

export function useAgregarVariantes(id: number) {
  return useCambioProducto((solicitud: SolicitudAgregarVariantes) =>
    api<ProductoDetalle>(`/productos/${id}/variantes`, { metodo: 'POST', cuerpo: solicitud }),
  )
}

export function useActualizarVariante(id: number) {
  return useCambioProducto(({ varianteId, solicitud }: { varianteId: number; solicitud: SolicitudVariante }) =>
    api<ProductoDetalle>(`/productos/${id}/variantes/${varianteId}`, { metodo: 'PUT', cuerpo: solicitud }),
  )
}

export function useCambiarEstadoVariante(id: number) {
  return useCambioProducto(({ varianteId, activo }: { varianteId: number; activo: boolean }) =>
    api<ProductoDetalle>(`/productos/${id}/variantes/${varianteId}/estado`, { metodo: 'PUT', cuerpo: { activo } }),
  )
}

export function useCambiarPrecioVariantes(id: number) {
  return useCambioProducto((solicitud: SolicitudPrecioVariantes) =>
    api<ProductoDetalle>(`/productos/${id}/variantes/precio`, { metodo: 'PUT', cuerpo: solicitud }),
  )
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

/** Pide un código de barras interno libre (botón "Generar"). Gasta un número de la secuencia; no se guarda hasta guardar el formulario. */
export function useGenerarCodigoBarras() {
  return useMutation({
    mutationFn: () => api<CodigoBarrasGenerado>('/productos/codigos-barras-generados', { metodo: 'POST' }),
  })
}
