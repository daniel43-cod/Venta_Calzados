import type { ProductoDetalle, ProductoResumen } from './tipos.ts'

/** Lo que necesitan las acciones: lo trae el producto de la lista y se calcula del detalle. */
export type EstadoProducto = Pick<ProductoResumen, 'id' | 'nombre' | 'publicado' | 'activo' | 'variantesActivas'>

export function estadoDeDetalle(producto: ProductoDetalle): EstadoProducto {
  const { id, nombre, publicado, activo } = producto
  return { id, nombre, publicado, activo, variantesActivas: producto.variantes.filter((v) => v.activo).length }
}

/** Lo que se puede hacer con un producto desde la lista o el detalle (pide productos.gestionar). */
export type AccionProducto = 'publicar' | 'despublicar' | 'activar' | 'desactivar'

/**
 * Solo se confirma lo que quita el producto de la vista de los clientes; publicar y activar van directo
 * (recomendación aceptada por el dueño). Activar no lo vuelve a publicar.
 */
export const PIDE_CONFIRMACION: Readonly<Record<AccionProducto, boolean>> = {
  publicar: false,
  despublicar: true,
  activar: false,
  desactivar: true,
}

export const TEXTO_HECHO: Readonly<Record<AccionProducto, string>> = {
  publicar: 'Producto publicado en la tienda en línea.',
  despublicar: 'Producto quitado de la tienda en línea.',
  activar: 'Producto activado. Sigue sin publicar hasta que lo publiques.',
  desactivar: 'Producto desactivado.',
}

/** La acción del botón de tienda en línea según cómo está el producto. */
export function accionDePublicacion(producto: EstadoProducto): AccionProducto {
  return producto.publicado ? 'despublicar' : 'publicar'
}

export function accionDeEstado(producto: EstadoProducto): AccionProducto {
  return producto.activo ? 'desactivar' : 'activar'
}

/** Por qué no se puede publicar todavía (mismas reglas que Producto.Publicar en el dominio), o null si se puede. */
export function motivoParaNoPublicar(producto: EstadoProducto): string | null {
  if (producto.publicado) return null
  if (!producto.activo) return 'actívalo primero'
  if (producto.variantesActivas === 0) return 'necesita al menos una talla activa'
  return null
}
